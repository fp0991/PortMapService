(() => {
    const languages = ["en", "fr", "ja", "ko", "zh-CN", "zh-TW", "it", "es"];
    const rows = globalThis.portMapErrorRows;
    const parameters = Object.fromEntries(Object.entries(rows).map(([code, messages]) => [
        code, [...new Set(Array.from(messages[0].matchAll(/\{([a-zA-Z][a-zA-Z0-9]*)\}/g), (match) => match[1]))]
    ]));
    globalThis.portMapErrorMessages = Object.fromEntries(languages.map((language, index) =>
        [language, Object.fromEntries(Object.entries(rows).map(([code, messages]) => [code, messages[index]]))]));

    function describe(issue) {
        if (!issue || !Object.hasOwn(rows, issue.code)) return null;
        const args = Array.isArray(issue.args) ? issue.args : [];
        const values = Object.fromEntries(parameters[issue.code].map((name, index) => [name, args[index]]));
        return [issue.code, values];
    }

    globalThis.portMapErrorMessage = (issue, status, isListener = false) => {
        const description = describe(issue);
        if (description) return description;
        if (isListener) return ["errorListen"];
        const fallback = {
            400: "errorInput", 401: "errorUnauthorized", 403: "errorForbidden", 404: "errorNotFound",
            409: "errorConflict", 413: "errorTooLarge", 415: "errorInput", 429: "errorRateLimit",
            500: "errorInternal"
        };
        return [fallback[status] ?? "errorRequestFailed", { status }];
    };
})();
