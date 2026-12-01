pub mod grpc;

use grpc::client::GrpcClient;
use serde::Serialize;
use tauri::{Manager, State};

#[derive(Debug, thiserror::Error)]
pub enum CommandError {
    #[error("gRPC error: {0}")]
    Grpc(#[from] tonic::Status),
}

impl Serialize for CommandError {
    fn serialize<S: serde::Serializer>(&self, s: S) -> Result<S::Ok, S::Error> {
        s.serialize_str(&self.to_string())
    }
}

type CmdResult<T> = Result<T, CommandError>;

#[tauri::command]
async fn greet(client: State<'_, GrpcClient>, name: String) -> CmdResult<String> {
    Ok(client.greet(name).await?)
}

#[tauri::command]
async fn add_item(
    client: State<'_, GrpcClient>,
    name: String,
    quantity: u32,
) -> CmdResult<grpc::inventory::Item> {
    Ok(client.add_item(name, quantity).await?)
}

#[tauri::command]
async fn list_items(client: State<'_, GrpcClient>) -> CmdResult<Vec<grpc::inventory::Item>> {
    Ok(client.list_items().await?)
}

#[tauri::command]
async fn health(client: State<'_, GrpcClient>) -> CmdResult<String> {
    Ok(client.health().await?)
}

pub fn init_tracing() {
    use tracing_subscriber::{fmt, EnvFilter};
    let _ = fmt()
        .with_env_filter(EnvFilter::try_from_default_env().unwrap_or_else(|_| "info".into()))
        .try_init();
}

#[cfg_attr(mobile, tauri::mobile_entry_point)]
pub fn run() {
    init_tracing();

    tauri::Builder::default()
        .plugin(tauri_plugin_opener::init())
        .setup(|app| {
            // Start the embedded gRPC server on an ephemeral port, then connect a client to it.
            let client = tauri::async_runtime::block_on(async {
                let listener = tokio::net::TcpListener::bind("127.0.0.1:0").await?;
                let addr = listener.local_addr()?;
                tracing::info!("embedded gRPC server on {addr}");
                tauri::async_runtime::spawn(async move {
                    if let Err(e) = grpc::server::serve(listener).await {
                        tracing::error!("gRPC server exited: {e:#}");
                    }
                });
                GrpcClient::connect(addr).await
            })?;
            app.manage(client);
            Ok(())
        })
        .invoke_handler(tauri::generate_handler![greet, add_item, list_items, health])
        .run(tauri::generate_context!())
        .expect("error while running tauri application");
}
