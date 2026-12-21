# Farmlands Product Assistant

A small web app for a rural supplies store. A customer can browse the catalogue, search it by keyword, or ask a plain-language question such as **"What do I need to fence 2ha for sheep?"** and get back a priced list of products from the catalogue. They can add a list to a cart and save it as an order.

This is the take-home exercise in `exercise_brief.txt`. It is a small slice built to be correct, not a finished store. Duplicate saves are checked and refused, but saving is not event driven: no event is raised and no separate process handles one. That is a future enhancement. See [What I did not build](#what-i-did-not-build).

## Run it

You need:

- the **.NET 10 SDK**
- **SQL Server** the app can reach: a default local instance (`localhost`), SQL Express or LocalDB

The quickest way is to double-click `run.bat` in the repository root, or run it from a terminal:

```powershell
.\run.bat
```

`run.bat` starts PowerShell with the right settings and runs `scripts\run.ps1`. It passes any options on, and if it fails when double-clicked it waits for a key press so you can read the message. You can also call the script directly:

```powershell
powershell -ExecutionPolicy Bypass -File scripts\run.ps1
```

The script checks the SDK, checks SQL Server is reachable, checks the port is free, builds, starts Kestrel and opens the browser at <http://localhost:5048>. Press Ctrl+C to stop it. Options:

| Option | What it does |
| --- | --- |
| `-ConnectionString "..."` | Use another SQL Server. The default is the one in `Farmlands/appsettings.json`. |
| `-Port 5050` | Listen on another port. |
| `-RunTests` | Run the tests first and stop if any fail. |
| `-NoBrowser` | Do not open the browser. |

For LocalDB, for example:

```powershell
.\run.bat -ConnectionString "Server=(localdb)\MSSQLLocalDB;Database=farmlands;Trusted_Connection=True;TrustServerCertificate=True"
```

Without the script:

```powershell
dotnet run --project Farmlands
```

There is no separate database step. On start-up the app creates the `farmlands` database if it is missing, creates the tables, adds the default customer (Bob) and loads the catalogue from `Farmlands.Infrastructure/Seeding/SeedData.sql` (52 products in 8 categories). Each part skips itself if its data is already there, so restarting is safe. To start again from scratch, drop the database. The tables are drawn in [docs/database-schema.md](docs/database-schema.md).

## Use it

- **Catalogue** lists every product with price, GST, and stock status. The search box at the top works here too.
- **Ask** takes a question or a few keywords. Try:
  - `What do I need to fence 2ha for sheep?` gives two priced fence lists.
  - `How much fence for 800m for cattle?`
  - `drench for lambs` gives matching products.
- **Add to cart** buttons appear on each fence list, each matching product and each optional tool.
- **Cart** (top right) lets you change quantities, remove lines and save the cart as a named order.
- **Saved orders** (top right) lists past orders at today's prices. "Add to cart" on an order puts its products back in the cart.

For the 2 ha sheep example the assistant works out 566 m of fence (a square paddock) with 4 strain points, and offers a woven netting fence at $4,013.50 and a multi-wire electric fence at $3,185.80. These totals come from the seed prices. I worked them out by hand and they are asserted in the tests. The electric option flags that in-line wire strainers are short on stock (it needs 20, 8 are on hand).

## Run the tests

```powershell
dotnet test Farmlands.slnx
```

There are 277 tests (xUnit). They cover:

- the domain types: ids, amounts, quantities, product attributes, stock status, saved lists, the cart and the cart review
- the assistant: question interpreting, keyword search, the fence calculations and options, and the end-to-end answer
- the database: the schema, the seeding, and the catalogue and saved-order queries

**The database tests need SQL Server LocalDB** (`(localdb)\MSSQLLocalDB`). Each one creates a throw-away database and deletes it afterwards. On a machine without LocalDB they are **skipped**, not failed, and the test summary shows the skipped count. The default app connection (`localhost`) is separate from this and is not used by the tests.

## How it works

```
question ──> IQuestionInterpreter ──> RequestValidator ──> KeywordSearch / FencePlanner ──> answer
(text)       "what was asked?"         "is that sane?"      plain code, catalogue only
```

| Project | What is in it |
| --- | --- |
| `Farmlands.Domain` | The model: products, amounts (whole NZD cents), quantities, saved lists, the cart and its review. No framework dependencies. |
| `Farmlands.Assistant` | The question interpreter, validation, keyword search and the fence calculations. Depends only on the domain. |
| `Farmlands.Infrastructure` | EF Core and SQL Server: schema, seeding, catalogue queries, saved orders. |
| `Farmlands` | The Razor Pages web app. |
| `Farmlands.Tests` | All tests. |

### Where an AI model plugs in

`IQuestionInterpreter` is the single plug-in point. It turns text into an `AssistantRequest` (wants fencing? which animal? what area or length? which keywords?). The stub, `RuleBasedInterpreter`, does this with regular expressions and word lists. To use a real model, implement `IQuestionInterpreter` and register it in `Program.cs` in place of the stub. Nothing else changes.

The interpreter returns **structure only, never products**. Everything it returns is checked before anything is calculated, and the product list is always built by plain code from the catalogue. So a model that is wrong, or tries to invent something, cannot put an unknown product in a list:

- `RequestValidator` rejects implausible sizes (0.01 to 500 ha, 1 to 20,000 m) and unknown animals.
- If the interpreter throws, the customer gets a polite message and can type keywords instead. Cancellation is not swallowed.
- Questions longer than 500 characters are refused.
- Fence parts are found by tag and attribute, not by hard-coded SKU. Discontinued products are never suggested. Barbed wire is never used as plain wire. If a part is missing, that option is dropped with a warning instead of guessing.
- "Add to cart" does not trust the browser. The page sends only the question and the option name or SKU, and the server works the list out again.

### The two fence options

Sheep get a **woven netting fence** or a **multi-wire electric fence**. Cattle get a **post and wire fence** or a **multi-wire electric fence**. The option names and trade-offs come from `fencing_options.md`. Quantities come from simple rules of thumb in `FenceAssumptions.cs` (a strain point every 150 m, a post every 5 or 10 m, 5% allowance, and so on). **These numbers are placeholders** for the store's own figures. They are not fencing advice, and they are in one file so they are easy to check and change. Optional tools (a post rammer, pliers and so on) are listed separately and are not in the totals.

## Key decisions and trade-offs

- **Rules, not a model.** The brief allows a stub. A rule-based interpreter is predictable and testable, and the interface shows where a real model goes. The cost is that it only understands a handful of phrasings.
- **The model never chooses products.** This costs some flexibility, but it keeps the "AI suggests something it shouldn't" problem small and checkable.
- **Answers outside the rules are honest about it.** A question that is not about fencing falls back to keyword search, and the page says so. It does not pretend to have answered.
- **Money is whole cents** (`Amount`), so totals never drift. Each price says whether it includes GST, and a total says "GST varies by line" when lines differ.
- **One calculation.** The fence planner is the only place a fence list is worked out. The Ask page and the "add this list to cart" button both use it.
- **Domain types check themselves.** Ids, SKUs, quantities and amounts reject bad values when created, so the rest of the code does not re-check them.
- **A small schema.** It holds only what the exercise needs: no stores table, no store ID and no messaging tables.
- **The cart is in the session** (in memory). It is quick to build and needs no tables, but it is lost on restart and does not work across several servers. Saved orders are in the database.
- **Saved orders show today's prices.** A saved order stores products and quantities only, so it never goes out of date, but it is not a record of what was charged.
- **Saving keeps the cart, and duplicate orders are refused.** Saving does not clear the cart, and an order with exactly the same products and quantities as an existing one is rejected. The check is built into the saved-order service and runs on every save. It is not event driven: there is no event and no separate handler.
- **`EnsureCreated` instead of migrations.** It keeps first run to one command. The cost is that schema changes need a manual step or a migrations setup.
- **No sign-in.** Every order belongs to the default customer, Bob (id 1).

## What I did not build

**Event-driven saving.** The brief asks that saving a list raises an event, which a separate process handles without processing the same event twice.

Duplicate checking is implemented. The saved-order service refuses an order with exactly the same products and quantities as one the customer already saved, so saving the same cart twice does not create two orders. It is not event driven. Saving only writes the order to the database, and nothing is raised for a separate process to pick up. Making it event driven is a future enhancement.

How I would add it:

1. **Outbox.** In the same transaction that saves the order, insert an `outbox_messages` row (a new `event_id`, the type, a JSON payload and the time). A message cannot be lost if the app crashes between saving and publishing.
2. **Publisher.** A background worker reads unpublished outbox rows and sends them to a queue (for example Azure Service Bus), then marks them sent. This gives at-least-once delivery, so duplicates are expected.
3. **Idempotent consumer.** A separate process has a `processed_messages` table with `event_id` as the primary key. It inserts the id **in the same transaction as its work**. If the insert fails because the id exists, the message was already handled and it is skipped.
4. **Failures.** Retry with back-off, and dead-letter poison messages so one bad event cannot block the rest.
5. **Tests.** Handle the same event twice and assert one effect. Crash between the work and the acknowledgement and assert it is still one effect.

Also next, roughly in order:

- Confirm the placeholder fence numbers and the two options per animal with someone from the store.
- Replace the session cart with a database cart, and add sign-in.
- Let the tests use a connection string from configuration, so they run against the same SQL Server the app uses and not only LocalDB.
- Use EF migrations in place of `EnsureCreated`.
- An error page. Outside Development an unhandled error shows the browser's bare 500 page, because no error handler is set up. The run script starts the app in Development, which shows the detailed developer error page.
- Log interpreter failures. They are caught and hidden from the customer today, but not logged.
- A browser-level test of the pages. The tests cover the domain, assistant and database, but there are no automated tests of the Razor Pages.

## How I used AI tools

I used **Factory's Droid**, an AI coding agent, throughout. I wrote the plan (`plan.txt`) and made the scope decisions. Droid wrote most of the code and tests under my direction, one step at a time.

Where it helped:

- Writing tests first for the calculations, cart and saved orders, then the code to pass them.
- The domain model, the SQL Server schema and its diagram.
- The keyword search, question interpreter and fence calculations from my notes in `fencing_options.md`.
- The run script, which it also ran for real against LocalDB, including its failure messages.

Where it needed correcting or checking:

- **Placeholder numbers.** The quantities in the fence rules are Droid's rules of thumb, which I reviewed and accepted for now. They are not real fencing guidance.
- **A real bug a test caught.** The cart is kept in the session as JSON. It was first written with capital-letter property names but read back with lower-case ones, so the cart came back empty every time it was loaded. Saved orders were not affected. A round-trip test failed straight away.
- **A wrong environment.** The first version of the run script started the app in Production, not Development. The log said so, which is how it was caught.
- **Totals.** I checked the 2 ha example totals by hand rather than trusting the output.
- **What was not checked.** The Razor Pages have no automated tests, so how they look and behave needs a person using a browser.
