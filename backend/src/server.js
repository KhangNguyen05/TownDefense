import { createPool, migrate } from "./db.js";
import { createApp } from "./app.js";

const pool = await createPool();
await migrate(pool);
const port = process.env.PORT || 3000;
createApp(pool).listen(port, () => console.log(`Tower Defense API on :${port}`));
