import type { ReactNode } from "react";

export function Card({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <section style={{ border: "1px solid #8884", borderRadius: 12, padding: "1rem", margin: "0.5rem 0" }}>
      <h3 style={{ marginTop: 0 }}>{title}</h3>
      {children}
    </section>
  );
}
