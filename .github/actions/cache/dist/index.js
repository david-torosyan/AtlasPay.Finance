/******/ var __webpack_modules__ = ({

/***/ 167
(module) {

module.exports = eval("require")("@actions/cache");


/***/ },

/***/ 746
(module) {

module.exports = eval("require")("@actions/core");


/***/ }

/******/ });
/************************************************************************/
/******/ // The module cache
/******/ var __webpack_module_cache__ = {};
/******/ 
/******/ // The require function
/******/ function __nccwpck_require__(moduleId) {
/******/ 	// Check if module is in cache
/******/ 	var cachedModule = __webpack_module_cache__[moduleId];
/******/ 	if (cachedModule !== undefined) {
/******/ 		return cachedModule.exports;
/******/ 	}
/******/ 	// Create a new module (and put it into the cache)
/******/ 	var module = __webpack_module_cache__[moduleId] = {
/******/ 		// no module.id needed
/******/ 		// no module.loaded needed
/******/ 		exports: {}
/******/ 	};
/******/ 
/******/ 	// Execute the module function
/******/ 	var threw = true;
/******/ 	try {
/******/ 		__webpack_modules__[moduleId](module, module.exports, __nccwpck_require__);
/******/ 		threw = false;
/******/ 	} finally {
/******/ 		if(threw) delete __webpack_module_cache__[moduleId];
/******/ 	}
/******/ 
/******/ 	// Return the exports of the module
/******/ 	return module.exports;
/******/ }
/******/ 
/************************************************************************/
/******/ /* webpack/runtime/asset-relocator-loader */
/******/ if (typeof __nccwpck_require__ !== 'undefined') __nccwpck_require__.ab = decodeURIComponent(new URL('.', import.meta.url).pathname).slice(import.meta.url.match(/^file:\/\/\/\w:/) ? 1 : 0, -1) + "/";
/******/ 
/************************************************************************/
/* harmony import */ var _actions_core__WEBPACK_IMPORTED_MODULE_0__ = __nccwpck_require__(746);
/* harmony import */ var _actions_cache__WEBPACK_IMPORTED_MODULE_1__ = __nccwpck_require__(167);



async function run() {
    try {
        const operation = _actions_core__WEBPACK_IMPORTED_MODULE_0__.getInput("operation");
        const path = _actions_core__WEBPACK_IMPORTED_MODULE_0__.getInput("path");
        const key = _actions_core__WEBPACK_IMPORTED_MODULE_0__.getInput("key");

        if (operation === "restore") {
            const restoredKey = await _actions_cache__WEBPACK_IMPORTED_MODULE_1__.restoreCache([path], key);

            if (restoredKey) {
                _actions_core__WEBPACK_IMPORTED_MODULE_0__.info("Cache found");
                _actions_core__WEBPACK_IMPORTED_MODULE_0__.setOutput("cache-hit", "true");
            } else {
                _actions_core__WEBPACK_IMPORTED_MODULE_0__.info("Cache not found");
                _actions_core__WEBPACK_IMPORTED_MODULE_0__.setOutput("cache-hit", "false");
            }
        } else if (operation === "save") {
            const cacheId = await _actions_cache__WEBPACK_IMPORTED_MODULE_1__.saveCache([path], key);

            if (cacheId !== -1) {
                _actions_core__WEBPACK_IMPORTED_MODULE_0__.info(`Cache saved. ID: ${cacheId}`);
            } else {
                _actions_core__WEBPACK_IMPORTED_MODULE_0__.warning("Cache was not saved");
            }
        } else {
            _actions_core__WEBPACK_IMPORTED_MODULE_0__.setFailed(`Invalid operation: ${operation}`);
        }
    } catch (error) {
        _actions_core__WEBPACK_IMPORTED_MODULE_0__.setFailed(error.message);
    }
}

run();
