use std::{env, path::PathBuf};

fn main() -> Result<(), Box<dyn std::error::Error>> {
    // Use a vendored protoc so CI runners don't need protobuf-compiler installed.
    let protoc = protoc_bin_vendored::protoc_bin_path()?;
    // SAFETY: build scripts are single-threaded.
    unsafe { env::set_var("PROTOC", protoc) };
    let include = protoc_bin_vendored::include_path()?;

    let out_dir = PathBuf::from(env::var("OUT_DIR")?);
    tonic_prost_build::configure()
        .file_descriptor_set_path(out_dir.join("descriptor.bin"))
        .type_attribute("inventory.v1.Item", "#[derive(serde::Serialize)]")
        .field_attribute("inventory.v1.Item.created_at", "#[serde(skip)]")
        .compile_protos(
            &[PathBuf::from("../proto/greeter.proto"), PathBuf::from("../proto/inventory.proto")],
            &[PathBuf::from("../proto"), include],
        )?;

    println!("cargo:rerun-if-changed=../proto");
    tauri_build::build();
    Ok(())
}
