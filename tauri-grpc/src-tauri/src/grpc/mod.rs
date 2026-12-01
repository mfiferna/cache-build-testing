pub mod client;
pub mod server;

pub mod greeter {
    tonic::include_proto!("greeter.v1");
}

pub mod inventory {
    tonic::include_proto!("inventory.v1");
}

pub const FILE_DESCRIPTOR_SET: &[u8] = tonic::include_file_descriptor_set!("descriptor");
