//! Standalone headless gRPC server (handy for poking with grpcurl).

#[tokio::main]
async fn main() -> anyhow::Result<()> {
    tauri_grpc_lib::init_tracing();
    let addr = std::env::var("GRPC_ADDR").unwrap_or_else(|_| "127.0.0.1:50051".into());
    let listener = tokio::net::TcpListener::bind(&addr).await?;
    tracing::info!("gRPC server listening on {addr}");
    tauri_grpc_lib::grpc::server::serve(listener).await
}
