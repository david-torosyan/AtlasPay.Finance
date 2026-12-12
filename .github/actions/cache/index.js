const core = require("@actions/core");
const cache = require("@actions/cache");

async function run() {
    try {
        const operation = core.getInput("operation");
        const path = core.getInput("path");
        const key = core.getInput("key");

        if (operation === "restore") {
            const restoredKey = await cache.restoreCache([path], key);

            if (restoredKey) {
                core.info("Cache found");
                core.setOutput("cache-hit", "true");
            } else {
                core.info("Cache not found");
                core.setOutput("cache-hit", "false");
            }
        } else if (operation === "save") {
            const cacheId = await cache.saveCache([path], key);

            if (cacheId !== -1) {
                core.info(`Cache saved. ID: ${cacheId}`);
            } else {
                core.warning("Cache was not saved");
            }
        } else {
            core.setFailed(`Invalid operation: ${operation}`);
        }
    } catch (error) {
        core.setFailed(error.message);
    }
}

run();