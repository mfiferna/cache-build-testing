import { invoke } from "@tauri-apps/api/core";

interface Item {
  id: number;
  name: string;
  quantity: number;
}

const $ = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;

async function greet(name: string): Promise<string> {
  return invoke<string>("greet", { name });
}

async function addItem(name: string, quantity: number): Promise<Item> {
  return invoke<Item>("add_item", { name, quantity });
}

async function listItems(): Promise<Item[]> {
  return invoke<Item[]>("list_items");
}

async function health(): Promise<string> {
  return invoke<string>("health");
}

function renderItems(items: Item[]) {
  const list = $<HTMLUListElement>("item-list");
  list.replaceChildren(
    ...items.map((item) => {
      const li = document.createElement("li");
      li.textContent = `#${item.id} ${item.name} x${item.quantity}`;
      return li;
    }),
  );
}

window.addEventListener("DOMContentLoaded", () => {
  $<HTMLFormElement>("greet-form").addEventListener("submit", async (e) => {
    e.preventDefault();
    const name = $<HTMLInputElement>("greet-input").value;
    $("greet-msg").textContent = await greet(name);
  });

  $<HTMLFormElement>("item-form").addEventListener("submit", async (e) => {
    e.preventDefault();
    const name = $<HTMLInputElement>("item-name").value;
    const qty = Number($<HTMLInputElement>("item-qty").value);
    await addItem(name, qty);
    renderItems(await listItems());
  });

  $("health-btn").addEventListener("click", async () => {
    $("health-msg").textContent = await health();
  });

  listItems().then(renderItems).catch(console.error);
});
