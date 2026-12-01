import type { ButtonHTMLAttributes } from "react";

export type ButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  variant?: "primary" | "secondary";
};

export function Button({ variant = "primary", style, ...rest }: ButtonProps) {
  const palette =
    variant === "primary"
      ? { background: "#396cd8", color: "#fff", border: "1px solid #396cd8" }
      : { background: "transparent", color: "inherit", border: "1px solid currentColor" };
  return <button style={{ padding: "0.5rem 1rem", borderRadius: 8, cursor: "pointer", ...palette, ...style }} {...rest} />;
}
