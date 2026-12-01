import * as grpc from "@grpc/grpc-js";
import request from "supertest";
import { afterAll, beforeAll, describe, expect, it } from "vitest";
import { createGrpcServer, GreeterClient, startGrpcServer } from "./grpc.js";
import { createHttpApp } from "./http.js";
import { ProductStore } from "./store.js";

describe("http api", () => {
  const app = createHttpApp(new ProductStore());

  it("reports health", async () => {
    await request(app).get("/healthz").expect(200, { status: "ok" });
  });

  it("creates and fetches a product", async () => {
    const created = await request(app)
      .post("/api/products")
      .send({ name: "Widget", sku: "WID-0001", price: 9.5, stock: 3 })
      .expect(201);
    const fetched = await request(app).get(`/api/products/${created.body.id}`).expect(200);
    expect(fetched.body.sku).toBe("WID-0001");
  });

  it("rejects invalid input", async () => {
    await request(app).post("/api/products").send({ name: "", sku: "x", price: -1 }).expect(400);
  });

  it("rejects duplicate SKUs", async () => {
    await request(app).post("/api/products").send({ name: "A", sku: "DUP-0001", price: 1 }).expect(201);
    await request(app).post("/api/products").send({ name: "B", sku: "DUP-0001", price: 1 }).expect(409);
  });
});

describe("grpc greeter", () => {
  const server = createGrpcServer();
  let client: grpc.Client & Record<string, Function>;

  beforeAll(async () => {
    const port = await startGrpcServer(server, "127.0.0.1:0");
    client = new GreeterClient(`127.0.0.1:${port}`, grpc.credentials.createInsecure()) as never;
  });

  afterAll(() => {
    client.close();
    server.forceShutdown();
  });

  it("says hello", async () => {
    const reply = await new Promise<{ message: string }>((resolve, reject) =>
      client.SayHello({ name: "CI" }, (err: Error | null, res: { message: string }) => (err ? reject(err) : resolve(res))),
    );
    expect(reply.message).toBe("Hello, CI! (via gRPC)");
  });
});
