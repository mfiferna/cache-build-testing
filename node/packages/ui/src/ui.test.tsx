import { cleanup, render, screen } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";
import { Button, ProductCard } from "./index.js";

afterEach(cleanup);

describe("ui", () => {
  it("renders a product card", () => {
    render(<ProductCard product={{ name: "Widget", sku: "WID-0001", price: 4, stock: 2 }} />);
    expect(screen.getByText("Widget")).toBeTruthy();
    expect(screen.getByText("Only 2 left")).toBeTruthy();
  });

  it("renders a button", () => {
    render(<Button>Click</Button>);
    expect(screen.getByRole("button", { name: "Click" })).toBeTruthy();
  });
});
