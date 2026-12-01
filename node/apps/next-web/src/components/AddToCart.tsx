"use client";

import { useState } from "react";
import { Button } from "@repo/ui";

export function AddToCart({ max }: { max: number }) {
  const [qty, setQty] = useState(0);
  return (
    <div className="mt-6 flex items-center gap-4">
      <Button disabled={qty >= max} onClick={() => setQty((q) => q + 1)}>
        Add to cart
      </Button>
      <span>{qty} in cart</span>
    </div>
  );
}
