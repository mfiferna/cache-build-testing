use std::{
    collections::BTreeMap,
    pin::Pin,
    sync::{
        atomic::{AtomicU64, Ordering},
        Arc,
    },
    time::{Duration, SystemTime, UNIX_EPOCH},
};

use tokio::{
    net::TcpListener,
    sync::{broadcast, RwLock},
};
use tokio_stream::{wrappers::TcpListenerStream, Stream, StreamExt};
use tonic::{transport::Server, Request, Response, Status};

use super::{
    greeter::{
        greeter_server::{Greeter, GreeterServer},
        HelloReply, HelloRequest,
    },
    inventory::{
        inventory_server::{Inventory, InventoryServer},
        item_event::Kind,
        AddItemRequest, GetItemRequest, Item, ItemEvent, ListItemsResponse,
    },
    FILE_DESCRIPTOR_SET,
};

type BoxStream<T> = Pin<Box<dyn Stream<Item = Result<T, Status>> + Send + 'static>>;

fn now_ms() -> i64 {
    SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|d| d.as_millis() as i64)
        .unwrap_or_default()
}

#[derive(Default)]
pub struct GreeterService;

#[tonic::async_trait]
impl Greeter for GreeterService {
    async fn say_hello(&self, req: Request<HelloRequest>) -> Result<Response<HelloReply>, Status> {
        let name = req.into_inner().name;
        let name = if name.trim().is_empty() { "stranger".into() } else { name };
        Ok(Response::new(HelloReply {
            message: format!("Hello, {name}! (via gRPC)"),
            served_at_unix_ms: now_ms(),
        }))
    }

    type SayHelloStreamStream = BoxStream<HelloReply>;

    async fn say_hello_stream(
        &self,
        req: Request<HelloRequest>,
    ) -> Result<Response<Self::SayHelloStreamStream>, Status> {
        let name = req.into_inner().name;
        let stream = tokio_stream::iter(1..=3).then(move |i| {
            let name = name.clone();
            async move {
                tokio::time::sleep(Duration::from_millis(50)).await;
                Ok(HelloReply {
                    message: format!("Hello #{i}, {name}!"),
                    served_at_unix_ms: now_ms(),
                })
            }
        });
        Ok(Response::new(Box::pin(stream)))
    }
}

pub struct InventoryService {
    next_id: AtomicU64,
    items: RwLock<BTreeMap<u64, Item>>,
    events: broadcast::Sender<ItemEvent>,
}

impl Default for InventoryService {
    fn default() -> Self {
        let (events, _) = broadcast::channel(64);
        Self {
            next_id: AtomicU64::new(1),
            items: RwLock::default(),
            events,
        }
    }
}

#[tonic::async_trait]
impl Inventory for InventoryService {
    async fn add_item(&self, req: Request<AddItemRequest>) -> Result<Response<Item>, Status> {
        let req = req.into_inner();
        if req.name.trim().is_empty() {
            return Err(Status::invalid_argument("name must not be empty"));
        }
        let id = self.next_id.fetch_add(1, Ordering::Relaxed);
        let ms = now_ms();
        let item = Item {
            id,
            name: req.name,
            quantity: req.quantity,
            created_at: Some(prost_types::Timestamp {
                seconds: ms / 1000,
                nanos: ((ms % 1000) * 1_000_000) as i32,
            }),
            labels: req.labels,
        };
        self.items.write().await.insert(id, item.clone());
        let _ = self.events.send(ItemEvent {
            kind: Kind::Added as i32,
            item: Some(item.clone()),
        });
        Ok(Response::new(item))
    }

    async fn get_item(&self, req: Request<GetItemRequest>) -> Result<Response<Item>, Status> {
        let id = req.into_inner().id;
        self.items
            .read()
            .await
            .get(&id)
            .cloned()
            .map(Response::new)
            .ok_or_else(|| Status::not_found(format!("item {id} not found")))
    }

    async fn list_items(&self, _: Request<()>) -> Result<Response<ListItemsResponse>, Status> {
        let items = self.items.read().await.values().cloned().collect();
        Ok(Response::new(ListItemsResponse { items }))
    }

    async fn remove_item(&self, req: Request<GetItemRequest>) -> Result<Response<()>, Status> {
        let id = req.into_inner().id;
        let removed = self.items.write().await.remove(&id);
        match removed {
            Some(item) => {
                let _ = self.events.send(ItemEvent {
                    kind: Kind::Removed as i32,
                    item: Some(item),
                });
                Ok(Response::new(()))
            }
            None => Err(Status::not_found(format!("item {id} not found"))),
        }
    }

    type WatchItemsStream = BoxStream<ItemEvent>;

    async fn watch_items(&self, _: Request<()>) -> Result<Response<Self::WatchItemsStream>, Status> {
        let rx = self.events.subscribe();
        let stream = tokio_stream::wrappers::BroadcastStream::new(rx)
            .filter_map(|ev| ev.ok())
            .map(Ok);
        Ok(Response::new(Box::pin(stream)))
    }
}

/// Serve all gRPC services (plus health + reflection) on the given listener.
pub async fn serve(listener: TcpListener) -> anyhow::Result<()> {
    let (health_reporter, health_service) = tonic_health::server::health_reporter();
    health_reporter
        .set_serving::<GreeterServer<GreeterService>>()
        .await;
    health_reporter
        .set_serving::<InventoryServer<Arc<InventoryService>>>()
        .await;

    let reflection = tonic_reflection::server::Builder::configure()
        .register_encoded_file_descriptor_set(FILE_DESCRIPTOR_SET)
        .register_encoded_file_descriptor_set(tonic_health::pb::FILE_DESCRIPTOR_SET)
        .build_v1()?;

    let inventory = Arc::new(InventoryService::default());

    Server::builder()
        .timeout(Duration::from_secs(30))
        .layer(tower_http::trace::TraceLayer::new_for_grpc())
        .add_service(health_service)
        .add_service(reflection)
        .add_service(GreeterServer::new(GreeterService))
        .add_service(InventoryServer::from_arc(inventory))
        .serve_with_incoming(TcpListenerStream::new(listener))
        .await?;
    Ok(())
}
