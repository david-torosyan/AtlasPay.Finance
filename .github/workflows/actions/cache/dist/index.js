/******/ (() => { // webpackBootstrap
/******/ 	var __webpack_modules__ = ({

/***/ 167
(module) {

module.exports = eval("require")("@actions/cache");


/***/ },

/***/ 746
(module) {

module.exports = eval("require")("@actions/core");


/***/ }

/******/ 	});
/************************************************************************/
/******/ 	// The module cache
/******/ 	var __webpack_module_cache__ = {};
/******/ 	
/******/ 	// The require function
/******/ 	function __nccwpck_require__(moduleId) {
/******/ 		// Check if module is in cache
/******/ 		var cachedModule = __webpack_module_cache__[moduleId];
/******/ 		if (cachedModule !== undefined) {
/******/ 			return cachedModule.exports;
/******/ 		}
/******/ 		// Create a new module (and put it into the cache)
/******/ 		var module = __webpack_module_cache__[moduleId] = {
/******/ 			// no module.id needed
/******/ 			// no module.loaded needed
/******/ 			exports: {}
/******/ 		};
/******/ 	
/******/ 		// Execute the module function
/******/ 		var threw = true;
/******/ 		try {
/******/ 			__webpack_modules__[moduleId](module, module.exports, __nccwpck_require__);
/******/ 			threw = false;
/******/ 		} finally {
/******/ 			if(threw) delete __webpack_module_cache__[moduleId];
/******/ 		}
/******/ 	
/******/ 		// Return the exports of the module
/******/ 		return module.exports;
/******/ 	}
/******/ 	
/************************************************************************/
/******/ 	/* webpack/runtime/asset-relocator-loader */
/******/ 	if (typeof __nccwpck_require__ !== 'undefined') __nccwpck_require__.ab = __dirname + "/";
/******/ 	
/************************************************************************/
var __webpack_exports__ = {};
const core = __nccwpck_require__(746);
const cache = __nccwpck_require__(167);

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
module.exports = __webpack_exports__;
/******/ })()
;