import { createGrpcServer, startGrpcServer } from "./grpc.js";
import { createHttpApp } from "./http.js";
import { ProductStore } from "./store.js";

const store = new ProductStore();
const httpPort = Number(process.env.PORT ?? 3001);
const grpcAddr = process.env.GRPC_ADDR ?? "0.0.0.0:50052";

createHttpApp(store).listen(httpPort, () => console.log(`HTTP listening on :${httpPort}`));
const port = await startGrpcServer(createGrpcServer(), grpcAddr);
console.log(`gRPC listening on :${port}`);
