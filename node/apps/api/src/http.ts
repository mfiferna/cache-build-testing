import express, { type Express } from "express";
import { ProductInput } from "@repo/shared";
import type { ProductStore } from "./store.js";

export function createHttpApp(store: ProductStore): Express {
  const app = express();
  app.use(express.json());

  app.get("/healthz", (_req, res) => {
    res.json({ status: "ok" });
  });

  app.get("/api/products", (_req, res) => {
    res.json(store.list());
  });

  app.get("/api/products/:id", (req, res) => {
    const product = store.get(Number(req.params.id));
    if (!product) {
      res.status(404).json({ error: "not found" });
      return;
    }
    res.json(product);
  });

  app.post("/api/products", (req, res) => {
    const parsed = ProductInput.safeParse(req.body);
    if (!parsed.success) {
      res.status(400).json({ errors: parsed.error.issues.map((i) => i.message) });
      return;
    }
    try {
      res.status(201).json(store.add(parsed.data));
    } catch (err) {
      res.status(409).json({ error: (err as Error).message });
    }
  });

  return app;
}
