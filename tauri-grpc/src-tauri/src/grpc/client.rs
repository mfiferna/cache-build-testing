use std::collections::HashMap;

use tonic::transport::{Channel, Endpoint};
use tonic_health::pb::{health_client::HealthClient, HealthCheckRequest};

use super::{
    greeter::{greeter_client::GreeterClient, HelloRequest},
    inventory::{inventory_client::InventoryClient, AddItemRequest, Item},
};

/// Thin wrapper over the generated tonic clients sharing one HTTP/2 channel.
#[derive(Clone)]
pub struct GrpcClient {
    channel: Channel,
}

impl GrpcClient {
    pub async fn connect(addr: std::net::SocketAddr) -> anyhow::Result<Self> {
        let channel = Endpoint::from_shared(format!("http://{addr}"))?
            .connect_timeout(std::time::Duration::from_secs(5))
            .connect()
            .await?;
        Ok(Self { channel })
    }

    pub async fn greet(&self, name: String) -> Result<String, tonic::Status> {
        let reply = GreeterClient::new(self.channel.clone())
            .say_hello(HelloRequest { name })
            .await?;
        Ok(reply.into_inner().message)
    }

    pub async fn add_item(&self, name: String, quantity: u32) -> Result<Item, tonic::Status> {
        let reply = InventoryClient::new(self.channel.clone())
            .add_item(AddItemRequest {
                name,
                quantity,
                labels: HashMap::from([("source".into(), "tauri".into())]),
            })
            .await?;
        Ok(reply.into_inner())
    }

    pub async fn list_items(&self) -> Result<Vec<Item>, tonic::Status> {
        let reply = InventoryClient::new(self.channel.clone())
            .list_items(())
            .await?;
        Ok(reply.into_inner().items)
    }

    pub async fn health(&self) -> Result<String, tonic::Status> {
        let reply = HealthClient::new(self.channel.clone())
            .check(HealthCheckRequest { service: String::new() })
            .await?;
        Ok(format!("{:?}", reply.into_inner().status()))
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    async fn spawn_server() -> GrpcClient {
        let listener = tokio::net::TcpListener::bind("127.0.0.1:0").await.unwrap();
        let addr = listener.local_addr().unwrap();
        tokio::spawn(crate::grpc::server::serve(listener));
        GrpcClient::connect(addr).await.unwrap()
    }

    #[tokio::test]
    async fn greet_roundtrip() {
        let client = spawn_server().await;
        let msg = client.greet("CI".into()).await.unwrap();
        assert!(msg.contains("Hello, CI!"));
    }

    #[tokio::test]
    async fn inventory_roundtrip() {
        let client = spawn_server().await;
        let item = client.add_item("widget".into(), 3).await.unwrap();
        assert_eq!(item.quantity, 3);
        let items = client.list_items().await.unwrap();
        assert_eq!(items.len(), 1);
        assert_eq!(items[0].name, "widget");
    }

    #[tokio::test]
    async fn health_is_serving() {
        let client = spawn_server().await;
        assert_eq!(client.health().await.unwrap(), "Serving");
    }
}
