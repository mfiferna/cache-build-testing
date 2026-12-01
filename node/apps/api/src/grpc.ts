import { fileURLToPath } from "node:url";
import * as grpc from "@grpc/grpc-js";
import * as protoLoader from "@grpc/proto-loader";

const PROTO_PATH = fileURLToPath(new URL("../proto/greeter.proto", import.meta.url));

interface HelloRequest {
  name: string;
}
interface HelloReply {
  message: string;
  servedAtUnixMs: string;
}

const definition = protoLoader.loadSync(PROTO_PATH, { keepCase: false, longs: String, defaults: true });
// eslint-disable-next-line @typescript-eslint/no-explicit-any
const pkg = grpc.loadPackageDefinition(definition) as any;
export const GreeterClient: typeof grpc.Client = pkg.greeter.v1.Greeter;

export function createGrpcServer(): grpc.Server {
  const server = new grpc.Server();
  server.addService(pkg.greeter.v1.Greeter.service, {
    SayHello(
      call: grpc.ServerUnaryCall<HelloRequest, HelloReply>,
      callback: grpc.sendUnaryData<HelloReply>,
    ) {
      const name = call.request.name.trim() || "stranger";
      callback(null, { message: `Hello, ${name}! (via gRPC)`, servedAtUnixMs: String(Date.now()) });
    },
    SayHelloStream(call: grpc.ServerWritableStream<HelloRequest, HelloReply>) {
      for (let i = 1; i <= 3; i++) {
        call.write({ message: `Hello #${i}, ${call.request.name}!`, servedAtUnixMs: String(Date.now()) });
      }
      call.end();
    },
  });
  return server;
}

export function startGrpcServer(server: grpc.Server, addr: string): Promise<number> {
  return new Promise((resolve, reject) =>
    server.bindAsync(addr, grpc.ServerCredentials.createInsecure(), (err, port) =>
      err ? reject(err) : resolve(port),
    ),
  );
}
