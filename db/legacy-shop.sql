-- Practice 26: an "existing" database we did NOT design with EF.
-- snake_case names, a composite key, a view, defaults and a check constraint: typical legacy schema.
PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS customers (
    customer_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    full_name     TEXT    NOT NULL,
    email         TEXT    NOT NULL UNIQUE,
    phone         TEXT    NULL,
    created_at    TEXT    NOT NULL DEFAULT (datetime('now'))
);

CREATE TABLE IF NOT EXISTS categories (
    category_id   INTEGER PRIMARY KEY AUTOINCREMENT,
    name          TEXT    NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS products (
    product_id    INTEGER PRIMARY KEY AUTOINCREMENT,
    sku           TEXT    NOT NULL UNIQUE,
    name          TEXT    NOT NULL,
    unit_price    NUMERIC NOT NULL CHECK (unit_price >= 0),
    discontinued  INTEGER NOT NULL DEFAULT 0,
    category_id   INTEGER NULL REFERENCES categories(category_id) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS orders (
    order_id      INTEGER PRIMARY KEY AUTOINCREMENT,
    customer_id   INTEGER NOT NULL REFERENCES customers(customer_id),
    ordered_at    TEXT    NOT NULL DEFAULT (datetime('now')),
    status        TEXT    NOT NULL DEFAULT 'NEW'
);

-- composite primary key, no surrogate id
CREATE TABLE IF NOT EXISTS order_items (
    order_id      INTEGER NOT NULL REFERENCES orders(order_id) ON DELETE CASCADE,
    product_id    INTEGER NOT NULL REFERENCES products(product_id),
    quantity      INTEGER NOT NULL CHECK (quantity > 0),
    unit_price    NUMERIC NOT NULL,
    PRIMARY KEY (order_id, product_id)
);

CREATE VIEW IF NOT EXISTS v_customer_totals AS
SELECT c.customer_id, c.full_name, COUNT(DISTINCT o.order_id) AS order_count,
       COALESCE(SUM(oi.quantity * oi.unit_price), 0) AS total_spent
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.customer_id
LEFT JOIN order_items oi ON oi.order_id = o.order_id
GROUP BY c.customer_id, c.full_name;

INSERT INTO categories (name) VALUES ('Books'), ('Stationery');
INSERT INTO customers (full_name, email, phone) VALUES
  ('Nguyen Van A', 'a@example.com', '0900000001'),
  ('Tran Thi B',   'b@example.com', NULL);
INSERT INTO products (sku, name, unit_price, category_id) VALUES
  ('BK-001', 'C# in Depth', 45.00, 1),
  ('BK-002', 'Designing Data-Intensive Applications', 52.50, 1),
  ('ST-001', 'Notebook A5', 3.20, 2);
INSERT INTO orders (customer_id, status) VALUES (1, 'PAID'), (2, 'NEW');
INSERT INTO order_items (order_id, product_id, quantity, unit_price) VALUES
  (1, 1, 1, 45.00), (1, 3, 5, 3.20), (2, 2, 1, 52.50);
