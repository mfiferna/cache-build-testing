import { catalog } from "@/lib/catalog";

// No runtime data is accessed, so this is prerendered at build time.
export async function GET() {
  return Response.json(catalog);
}
