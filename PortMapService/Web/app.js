"use strict";

const byId = (id) => document.getElementById(id);
const storageKey = "portmap-session";
const refreshInterval = 5000;
const liveRefreshInterval = 1500;
const maxRateGapMs = 9000;
const i18n = globalThis.portMapI18n;
const message = (key, values) => [key, values];
const byteUnits = ["B", "KiB", "MiB", "GiB", "TiB", "PiB"];
const login = byId("login");
const dashboard = byId("dashboard");
const loginForm = byId("login-form");
const loginPassword = byId("login-password");
const ruleList = byId("rule-list");
const connectionsDialog = byId("connections-dialog");
const connectionsTable = byId("connections-table");
const connectionsList = byId("connections-list");
const connectionsMessage = byId("connections-message");
const probeButton = byId("probe-targets");
const probeProgress = byId("probe-progress");
const ruleDialog = byId("rule-dialog");
const ruleForm = byId("rule-form");
const ruleFields = byId("rule-fields");
const confirmDialog = byId("confirm-dialog");
const secondaryDialog = byId("secondary-dialog");
const secondaryForm = byId("secondary-form");
const secondaryPassword = byId("secondary-password");
const secondarySubmit = byId("secondary-submit");
const secondaryCancel = byId("secondary-cancel");
const secondaryError = byId("secondary-error");
const globalForm = byId("global-form");
const globalFields = byId("global-fields");
const globalPanel = byId("global-panel");
const visitorButton = byId("visitor-allow");
const tabs = [byId("rules-tab"), byId("global-tab"), byId("service-tab"), byId("api-keys-tab")].filter(Boolean);
const rows = new Map();
const probeResults = new Map();

const statusLabels = {
    listening: "liveListening",
    disabled: "liveDisabled",
    error: "liveListenFailed",
    pending: "liveWaitingStatus"
};
const probeLabels = {
    reachable: "liveReachable",
    unreachable: "liveUnreachable",
    timeout: "liveProbeTimeout",
    error: "liveProbeFailed"
};
const probeReasonLabels = {
    deadlineElapsed: "liveProbeDeadlineDetail",
    socketTimeout: "liveProbeSocketTimeoutDetail",
    dns: "liveProbeDnsDetail",
    refused: "liveProbeRefusedDetail",
    noRoute: "liveProbeNoRouteDetail",
    invalid: "liveProbeInvalidTargetDetail",
    other: "liveProbeOtherDetail"
};

let token = "";
let settings = null;
let listenAddresses = [];
let visitorIp = "";
let globalBase = null;
let globalDirty = false;
let ruleDraft = null;
let currentRead = null;
let currentWrite = null;
let authorizingWrite = false;
let replacingDraft = false;
let observedRevision = null;
let activeProbe = null;
let currentTraffic = null;
let trafficSample = null;
let selectedConnections = null;
let noticeMessage = null;

class UiError extends Error {
    constructor(description, status) {
        super();
        this.description = description;
        this.status = status;
    }
}

function errorDescription(error) {
    return error?.description ?? message("liveUnexpectedError");
}

function backendError(issue, status, isListener = false) {
    return globalThis.portMapErrorMessage?.(issue, status, isListener)
        ?? (isListener ? message("errorListen") : message("errorRequestFailed", { status }));
}

function setText(element, value) {
    const text = String(value);
    if (element.textContent !== text) element.textContent = text;
}

function showMessage(element, message = "") {
    i18n.set(element, message);
    element.hidden = !message;
}

function setConnection(state, label) {
    byId("connection").dataset.state = state;
    i18n.set(byId("connection-label"), message(label));
}

function showNotice(message = "") {
    noticeMessage = message;
    i18n.set(byId("notice-message"), message);
    byId("retry").hidden = !token;
    byId("notice").hidden = !message;
}

function showFeedback(message = "", isError = false) {
    const element = byId("feedback");
    element.dataset.error = String(isError);
    showMessage(element, message);
}

function storeToken(value) {
    try {
        if (value) sessionStorage.setItem(storageKey, value);
        else sessionStorage.removeItem(storageKey);
    } catch { /* Session storage is optional. */ }
}

function readToken() {
    try {
        sessionStorage.removeItem("portmap-token");
        return sessionStorage.getItem(storageKey) || "";
    } catch {
        return "";
    }
}

async function request(path, controller, {
    method = "GET", body, bearer = token, timeoutMs = 12_000, timeoutMessage = "liveRequestTimeout"
} = {}) {
    let timedOut = false;
    const timeout = setTimeout(() => {
        timedOut = true;
        controller.abort();
    }, timeoutMs);

    try {
        const headers = { "Accept-Language": document.documentElement.lang };
        if (bearer) headers.Authorization = `Bearer ${bearer}`;
        if (body) headers["Content-Type"] = "application/json";

        let response;
        try {
            response = await fetch(path, {
                method,
                headers,
                signal: controller.signal,
                cache: "no-store",
                body: body ? JSON.stringify(body) : undefined
            });
        } catch (error) {
            if (controller.signal.aborted) throw error;
            throw new UiError(message("liveNetworkError"));
        }

        const result = response.status === 204 ? null : await response.json().catch(() => null);
        if (controller.signal.aborted) throw new DOMException("", "AbortError");
        if (!response.ok) throw new UiError(backendError(result?.issue, response.status), response.status);

        return result;
    } catch (error) {
        if (timedOut) throw new UiError(message(timeoutMessage));
        throw error;
    } finally {
        clearTimeout(timeout);
    }
}

function requireState(result) {
    if (!Number.isSafeInteger(result?.settings?.revision) || !Array.isArray(result.settings.mappings) || !Array.isArray(result.statuses)) {
        throw new UiError(message("liveInvalidSettings"));
    }
    return result;
}

function showLogin() {
    currentRead?.abort();
    currentWrite?.abort();
    currentRead = currentWrite = null;
    token = "";
    listenAddresses = [];
    storeToken("");
    document.dispatchEvent(new Event("portmap:session-ended"));
    settings = globalBase = ruleDraft = null;
    cancelProbe();
    observedRevision = null;
    resetTraffic();
    renderResources();
    closeConnections();
    probeResults.clear();
    showProbeProgress();
    visitorIp = "";
    renderVisitor();
    globalDirty = false;
    ruleList.replaceChildren();
    rows.clear();
    ruleForm.reset();
    globalForm.reset();
    secondaryPassword.value = "";
    if (secondaryDialog.open) secondaryDialog.close();
    if (confirmDialog.open) confirmDialog.close("cancel");
    if (ruleDialog.open) ruleDialog.close();
    showFeedback();
    showMessage(byId("login-error"));
    showNotice();
    byId("rule-reload").hidden = true;
    byId("global-reload").hidden = true;
    byId("logout").hidden = true;
    i18n.set(byId("logout"), message("liveLogout"));
    byId("login-submit").disabled = false;
    dashboard.hidden = true;
    login.hidden = false;
    loginForm.reset();
    loginPassword.disabled = false;
    setConnection("offline", "liveSignedOut");
    loginPassword.focus();
}

async function signIn(password) {
    if (currentRead) return;
    const controller = new AbortController();
    currentRead = controller;
    login.hidden = false;
    byId("login-submit").disabled = true;
    loginPassword.disabled = true;
    showMessage(byId("login-error"));
    setConnection("pending", "liveConnecting");

    let authenticating = password !== undefined;
    try {
        if (authenticating) {
            const loginRequest = request("/api/login", controller, { method: "POST", body: { password }, bearer: "" });
            password = undefined;
            const session = await loginRequest;
            if (currentRead !== controller) return;
            if (typeof session?.token !== "string" || !session.token) throw new UiError(message("liveInvalidSession"));
            token = session.token;
            authenticating = false;
        }
        const result = requireState(await request("/api/state", controller));
        if (currentRead !== controller) return;
        storeToken(token);
        loginForm.reset();
        login.hidden = true;
        dashboard.hidden = false;
        byId("logout").hidden = false;
        setConnection("online", "liveOnline");
        selectTab(0);
        applySnapshot(result, "global");
        pollTraffic();
        byId("add-rule").focus();
    } catch (error) {
        if (currentRead !== controller) return;
        token = "";
        storeToken("");
        const description = error.status === 401 ? message(authenticating ? "liveWrongPassword" : "liveSessionExpired") :
            error.status === 429 ? message("liveLoginRateLimit") : errorDescription(error);
        showMessage(byId("login-error"), description);
        setConnection("offline", "liveDisconnected");
    } finally {
        if (currentRead === controller) {
            currentRead = null;
            byId("login-submit").disabled = false;
            loginPassword.disabled = false;
            if (!login.hidden) loginPassword.focus();
        }
    }
}

function expireSession() {
    token = "";
    listenAddresses = [];
    storeToken("");
    document.dispatchEvent(new Event("portmap:session-ended"));
    currentRead?.abort();
    currentRead = null;
    resetTraffic();
    renderResources();
    closeConnections();
    cancelProbe();
    showProbeProgress();
    setConnection("offline", "liveExpired");
    i18n.set(byId("logout"), message("liveSignInAgain"));
    showNotice(message("liveSessionExpired"));
    renderVisitor();
}

async function signOut() {
    if (currentWrite || authorizingWrite || replacingDraft) return;
    if (!token) {
        showLogin();
        return;
    }
    currentRead?.abort();
    currentRead = null;
    const controller = new AbortController();
    currentWrite = controller;
    stopTrafficRead();
    closeConnections();
    if (activeProbe) {
        cancelProbe();
        showProbeProgress(message("liveProbeStopped"));
    }
    const button = byId("logout");
    button.disabled = true;
    try {
        await request("/api/logout", controller, { method: "POST" });
        if (currentWrite === controller) showLogin();
    } catch (error) {
        if (currentWrite !== controller) return;
        if (error.status === 401) showLogin();
        else showFeedback(message("liveLogoutFailed", { detail: errorDescription(error) }), true);
    } finally {
        if (currentWrite === controller) currentWrite = null;
        renderProbeButton();
        button.disabled = false;
        if (!button.hidden) button.focus();
    }
}

function selectTab(index, moveFocus = false) {
    const keysWereOpen = byId("api-keys-tab")?.getAttribute("aria-selected") === "true";
    tabs.forEach((tab, tabIndex) => {
        const selected = tabIndex === index;
        tab.setAttribute("aria-selected", selected);
        tab.tabIndex = selected ? 0 : -1;
        byId(tab.getAttribute("aria-controls")).hidden = !selected;
    });
    byId("rules-note").hidden = index !== 0;
    if (tabs[index].id === "service-tab") document.dispatchEvent(new Event("portmap:service-settings-open"));
    const keysAreOpen = tabs[index].id === "api-keys-tab";
    if (keysAreOpen !== keysWereOpen) document.dispatchEvent(new Event(keysAreOpen ? "portmap:api-keys-open" : "portmap:api-keys-close"));
    if (moveFocus) tabs[index].focus();
}

function endpoint(host, port) {
    if (!host || !port) return "—";
    const address = host.includes(":") && !host.startsWith("[") ? `[${host}]` : host;
    return `${address}:${port}`;
}

function ruleName(rule) {
    return rule.name?.trim() || message("liveUnnamedRule");
}

function renderRules(mappings) {
    const ids = new Set(mappings.map((rule) => rule.id));
    for (const [id, row] of rows) {
        if (!ids.has(id)) {
            row.remove();
            rows.delete(id);
        }
    }

    let next = ruleList.firstElementChild;
    for (const rule of mappings) {
        let row = rows.get(rule.id);
        if (!row) {
            row = byId("rule-row").content.firstElementChild.cloneNode(true);
            row.dataset.id = rule.id;
            rows.set(rule.id, row);
            i18n.apply(row);
        }

        const name = ruleName(rule);
        i18n.set(row.querySelector(".rule-name"), name);
        setText(row.querySelector(".listen"), endpoint(rule.listenAddress, rule.listenPort));
        setText(row.querySelector(".target"), endpoint(rule.targetHost, rule.targetPort));
        renderProbeResult(rule.id);
        const actions = { edit: "liveActionEdit", toggle: rule.enabled ? "liveActionDisable" : "liveActionEnable", delete: "liveActionDelete" };
        for (const button of row.querySelectorAll(".row-actions button")) {
            const action = message(actions[button.dataset.action]);
            i18n.set(button, action);
            i18n.set(button, message("liveRuleAction", { action, name }), "aria-label");
        }

        if (row !== next) ruleList.insertBefore(row, next);
        next = row.nextElementSibling;
    }

    byId("rule-table").hidden = mappings.length === 0;
    byId("empty").hidden = mappings.length !== 0;
    i18n.set(byId("stat-total"), mappings.length);
}

function renderStatus(statuses) {
    const byRule = new Map(statuses.map((status) => [status.id, status]));
    const traffic = trafficSample?.revision === settings.revision ? trafficSample.rules : null;
    let listening = 0;
    let totalActive = 0;

    for (const rule of settings.mappings) {
        const row = rows.get(rule.id);
        const status = byRule.get(rule.id);
        const state = Object.hasOwn(statusLabels, status?.state) ? status.state : rule.enabled ? "pending" : "disabled";
        const active = traffic?.get(rule.id)?.activeConnections ?? status?.activeConnections ?? 0;
        const badge = row.querySelector(".state-badge");
        badge.dataset.state = state;
        i18n.set(badge, message(statusLabels[state]));
        showMessage(row.querySelector(".state-error"), status?.error ? backendError(status.issue, undefined, true) : "");

        renderConnectionCount(rule, row, active, status);
        if (state === "listening") listening += 1;
        totalActive += active;
    }

    i18n.set(byId("stat-listening"), listening);
    i18n.set(byId("stat-active"), totalActive);
}

function renderConnectionCount(rule, row, active, totals) {
    const button = row.querySelector(".active-count");
    if (totals) {
        button.dataset.accepted = totals.acceptedConnections;
        button.dataset.rejected = totals.rejectedConnections;
    }
    i18n.set(button, active);
    i18n.set(button, message("liveConnectionsLabel", { name: ruleName(rule), count: active }), "aria-label");
    i18n.set(button, button.dataset.accepted === undefined ? message("liveViewConnections") :
        message("liveConnectionTotals", { active, accepted: Number(button.dataset.accepted), rejected: Number(button.dataset.rejected) }), "title");
}

function formatBytes(bytes) {
    let unit = 0;
    while (bytes >= 1024 && unit < byteUnits.length - 1) {
        bytes /= 1024;
        unit += 1;
    }
    return `${i18n.number(bytes, true)} ${byteUnits[unit]}`;
}

function setRate(element, rate) {
    i18n.set(element, () => `${formatBytes(rate)}/s`);
}

function trafficCounter(value) {
    return Number.isSafeInteger(value) && value >= 0 ? value : null;
}

function trafficBytes(value) {
    return Number.isInteger(value) && value >= 0 ? value : null;
}

function renderResources(resources) {
    const cpu = resources?.cpuPercent;
    const memory = trafficBytes(resources?.workingSetBytes);
    const threads = trafficCounter(resources?.threadCount);
    const sockets = trafficCounter(resources?.pendingSocketOperations);
    i18n.set(byId("resource-cpu"), Number.isFinite(cpu) && cpu >= 0 ? () => i18n.percent(cpu) : "—");
    i18n.set(byId("resource-memory"), memory === null ? "—" : () => formatBytes(memory));
    i18n.set(byId("resource-threads"), threads ?? "—");
    i18n.set(byId("resource-sockets"), sockets ?? "—");
}

function trafficRate(current, previous, elapsed) {
    if (current == null || previous == null || elapsed <= 0 || elapsed > maxRateGapMs) return 0;
    const rate = (current - previous) * 1000 / elapsed;
    return Number.isFinite(rate) && rate > 0 ? rate : 0;
}

function stopTrafficRead() {
    const controller = currentTraffic;
    currentTraffic = null;
    controller?.abort();
}

function resetTraffic() {
    stopTrafficRead();
    trafficSample = null;
    showMessage(byId("traffic-message"));
    setRate(byId("stat-upload"), 0);
    setRate(byId("stat-download"), 0);
    for (const row of rows.values()) {
        setRate(row.querySelector(".upload-rate"), 0);
        setRate(row.querySelector(".download-rate"), 0);
    }
}

function applyTraffic(sample) {
    if (sample?.revision !== settings?.revision || sample?.revision !== observedRevision) return;
    if (trafficCounter(sample.sampledAtMs) == null || !Array.isArray(sample.rules) || sample.rules.length !== settings.mappings.length) {
        throw new UiError(message("liveInvalidTraffic"));
    }
    const previous = trafficSample;
    const elapsed = previous ? sample.sampledAtMs - previous.sampledAtMs : 0;
    if (previous && elapsed <= 0) return;
    const measurements = new Map();
    for (const rule of sample.rules) {
        if (typeof rule?.id !== "string" || measurements.has(rule.id)) throw new UiError(message("liveInvalidTraffic"));
        measurements.set(rule.id, {
            epoch: trafficCounter(rule.epoch),
            activeConnections: trafficCounter(rule.activeConnections) ?? 0,
            uploadBytes: trafficBytes(rule.uploadBytes),
            downloadBytes: trafficBytes(rule.downloadBytes)
        });
    }
    if (!settings.mappings.every((rule) => measurements.has(rule.id))) throw new UiError(message("liveInvalidTraffic"));

    let active = 0;
    let upload = 0;
    let download = 0;
    for (const rule of settings.mappings) {
        const data = measurements.get(rule.id);
        const prior = previous?.rules.get(rule.id);
        const sameListener = data.epoch > 0 && prior?.epoch === data.epoch;
        const up = sameListener ? trafficRate(data.uploadBytes, prior.uploadBytes, elapsed) : 0;
        const down = sameListener ? trafficRate(data.downloadBytes, prior.downloadBytes, elapsed) : 0;
        const row = rows.get(rule.id);
        setRate(row.querySelector(".upload-rate"), up);
        setRate(row.querySelector(".download-rate"), down);
        renderConnectionCount(rule, row, data.activeConnections);
        active += data.activeConnections;
        upload += up;
        download += down;
    }
    trafficSample = { revision: sample.revision, sampledAtMs: sample.sampledAtMs, rules: measurements };
    i18n.set(byId("stat-active"), active);
    setRate(byId("stat-upload"), upload);
    setRate(byId("stat-download"), download);
    renderResources(sample.resources);
    showMessage(byId("traffic-message"));
}

async function pollTraffic() {
    if (!token || dashboard.hidden || document.hidden || currentTraffic || currentWrite || !settings || settings.revision !== observedRevision) return;
    const controller = new AbortController();
    currentTraffic = controller;
    try {
        const sample = await request("/api/traffic", controller);
        if (currentTraffic === controller) applyTraffic(sample);
    } catch (error) {
        if (currentTraffic !== controller) return;
        if (error.status === 401) expireSession();
        else showMessage(byId("traffic-message"), message("liveTrafficRetry"));
    } finally {
        if (currentTraffic === controller) currentTraffic = null;
    }
}

function showConnectionsMessage(message = "", isError = false) {
    connectionsMessage.dataset.error = String(isError);
    showMessage(connectionsMessage, message);
}

function renderConnectionPeers(selection, peers) {
    const endpoints = new Map(peers.map((peer) => [endpoint(peer.ip, peer.port), peer]));
    for (const [key, row] of selection.rows) {
        if (!endpoints.has(key)) {
            row.remove();
            selection.rows.delete(key);
        }
    }

    let next = connectionsList.firstElementChild;
    for (const [key, peer] of endpoints) {
        let row = selection.rows.get(key);
        if (!row) {
            row = document.createElement("tr");
            row.insertCell().textContent = peer.ip;
            row.insertCell().textContent = String(peer.port);
            selection.rows.set(key, row);
        }
        if (row !== next) connectionsList.insertBefore(row, next);
        next = row.nextElementSibling;
    }
    connectionsTable.hidden = endpoints.size === 0;
}

function stopConnectionsRead() {
    if (!selectedConnections) return;
    const controller = selectedConnections.controller;
    selectedConnections.controller = null;
    controller?.abort();
}

function closeConnections() {
    stopConnectionsRead();
    if (connectionsDialog.open) connectionsDialog.close();
}

function markConnectionsRemoved(selection) {
    selection.removed = true;
    renderConnectionPeers(selection, []);
    showConnectionsMessage(message("liveRuleRemoved"), true);
}

function observeConnectionRule(mappings) {
    const selection = selectedConnections;
    if (!selection || !connectionsDialog.open) return;
    stopConnectionsRead();
    const rule = mappings.find((item) => item.id === selection.rule.id);
    if (!rule) {
        markConnectionsRemoved(selection);
        return;
    }

    const previous = selection.rule;
    const changedListener = previous.listenAddress !== rule.listenAddress || previous.listenPort !== rule.listenPort || previous.enabled !== rule.enabled;
    if (changedListener || selection.removed) {
        renderConnectionPeers(selection, []);
        showConnectionsMessage(message(rule.enabled ? "liveConnectionsLoading" : "liveConnectionsEmpty"));
    }
    selection.rule = rule;
    selection.removed = false;
    i18n.set(byId("connections-rule"), ruleName(rule));
}

function openConnections(rule, opener) {
    if (!token || connectionsDialog.open) return;
    stopConnectionsRead();
    selectedConnections = { rule, opener, controller: null, rows: new Map(), removed: false };
    connectionsList.replaceChildren();
    connectionsTable.hidden = true;
    i18n.set(byId("connections-rule"), ruleName(rule));
    showConnectionsMessage(message("liveConnectionsLoading"));
    connectionsDialog.showModal();
    pollConnections();
}

async function pollConnections() {
    const selection = selectedConnections;
    if (!token || document.hidden || !connectionsDialog.open || !selection || selection.controller || selection.removed) return;
    const controller = new AbortController();
    selection.controller = controller;
    try {
        const id = selection.rule.id;
        const result = await request(`/api/connections?ruleId=${encodeURIComponent(id)}`, controller);
        if (!connectionsDialog.open || selectedConnections !== selection || selection.controller !== controller) return;
        if (result?.id !== id || !Array.isArray(result.connections) || result.connections.some((peer) =>
            typeof peer?.ip !== "string" || !peer.ip || !Number.isInteger(peer.port) || peer.port < 1 || peer.port > 65535)) {
            throw new UiError(message("liveInvalidConnections"));
        }
        renderConnectionPeers(selection, result.connections);
        showConnectionsMessage(result.connections.length ? "" : message("liveConnectionsEmpty"));
    } catch (error) {
        if (!connectionsDialog.open || selectedConnections !== selection || selection.controller !== controller) return;
        if (error.status === 401) expireSession();
        else if (error.status === 404) markConnectionsRemoved(selection);
        else showConnectionsMessage(message("liveConnectionsRetry"), true);
    } finally {
        if (selection.controller === controller) selection.controller = null;
    }
}

function pollLiveData() {
    pollTraffic();
    pollConnections();
}

function showProbeProgress(message = "", isError = false) {
    probeProgress.dataset.error = String(isError);
    showMessage(probeProgress, message);
}

function renderProbeButton() {
    probeButton.disabled = !token || !settings?.mappings.length || !!activeProbe || !!currentWrite;
}

function cancelProbe() {
    const run = activeProbe;
    activeProbe = null;
    run?.controller.abort();
    renderProbeButton();
}

function renderProbeResult(id) {
    const element = rows.get(id)?.querySelector(".probe-result");
    if (!element) return;
    const result = probeResults.get(id);
    element.dataset.state = result?.status ?? "untested";
    i18n.set(element, message(probeLabels[result?.status] ?? "liveUntested"));
    const elapsed = Number.isFinite(result?.elapsedMs) ? message("liveProbeElapsed", { elapsed: result.elapsedMs }) : "";
    let detail = "";
    if (result?.status === "reachable" && result.remoteEndpoint) {
        detail = message("liveProbeConnectedDetail", { endpoint: result.remoteEndpoint });
    } else if (Object.hasOwn(probeReasonLabels, result?.reason)) {
        detail = message(probeReasonLabels[result.reason], { seconds: result.timeoutMs / 1000 });
    }
    i18n.set(element, detail && elapsed ? message("liveProbeResultDetail", { detail, elapsed }) : detail || elapsed, "title");
}

function observeSavedRevision(next) {
    if (observedRevision === next.revision) return;
    observedRevision = next.revision;
    resetTraffic();
    observeConnectionRule(next.mappings);

    if (activeProbe?.revision != null) {
        cancelProbe();
        showProbeProgress(message("liveProbeStoppedForSettings"), true);
    } else if (!activeProbe && probeProgress.dataset.error !== "true") {
        showProbeProgress();
    }

    if (!probeResults.size) return;
    const targets = new Map(next.mappings.map((rule) => [rule.id, rule]));
    for (const [id, result] of probeResults) {
        const rule = targets.get(id);
        if (!rule || rule.targetHost !== result.targetHost || rule.targetPort !== result.targetPort) {
            probeResults.delete(id);
            renderProbeResult(id);
        }
    }
}

async function probeTargets() {
    if (probeButton.disabled || currentWrite || authorizingWrite || replacingDraft) return;
    const run = { controller: new AbortController(), revision: null };
    activeProbe = run;
    renderProbeButton();
    showProbeProgress(message("liveProbePreparing"));

    try {
        const refreshed = await refresh(true, "probe");
        if (activeProbe !== run) return;
        if (!refreshed) throw new UiError(message("liveRefreshBeforeProbeFailed"));

        const targets = new Map(settings.mappings.map((rule) => [rule.id, rule]));
        const total = targets.size;
        if (!total) {
            showProbeProgress();
            return;
        }

        run.revision = settings.revision;
        const verified = new Set();
        let offset = 0;
        do {
            showProbeProgress(message("liveProbeProgress", { current: offset, total }));
            const batch = await request("/api/targets/probe", run.controller, {
                method: "POST",
                timeoutMs: 20_000,
                timeoutMessage: "liveProbeBatchTimeout",
                body: { revision: run.revision, offset }
            });
            if (activeProbe !== run) return;

            const end = offset + batch?.results?.length;
            if (batch?.revision !== run.revision || batch.total !== total || !Array.isArray(batch.results) ||
                end <= offset || end > total || batch.nextOffset !== (end < total ? end : null)) {
                throw new UiError(message("liveInvalidProbe"));
            }

            for (const result of batch.results) {
                const target = targets.get(result?.id);
                if (!target || verified.has(result.id) || !Object.hasOwn(probeLabels, result.status)) {
                    throw new UiError(message("liveInvalidProbe"));
                }
                verified.add(result.id);
                probeResults.set(result.id, { ...result, targetHost: target.targetHost, targetPort: target.targetPort });
                renderProbeResult(result.id);
            }
            offset = batch.nextOffset;
        } while (offset !== null);

        showProbeProgress(message("liveProbeComplete", { total }));
    } catch (error) {
        if (activeProbe !== run) return;
        if (error.status === 401) {
            expireSession();
        } else if (error.status === 409) {
            showProbeProgress(message("liveProbeStale"), true);
        } else {
            showProbeProgress(error.status === 429 ? message("liveProbeBusy") : errorDescription(error), true);
        }
    } finally {
        if (activeProbe === run) {
            activeProbe = null;
            renderProbeButton();
            if (!probeButton.disabled && document.activeElement === document.body && !byId("rules-panel").hidden) {
                probeButton.focus();
            }
        }
    }
}

function populateGlobal() {
    globalForm.elements.globalAllow.value = settings.globalAllow.join("\n");
    globalForm.elements.globalDeny.value = settings.globalDeny.join("\n");
    globalForm.elements.idleTimeoutSeconds.value = settings.idleTimeoutSeconds;
    globalDirty = false;
    globalBase = settings;
    globalFields.disabled = false;
    byId("global-save").disabled = true;
    byId("global-reload").hidden = true;
    showMessage(byId("global-error"));
}

function includesIp(entries, ip) {
    const address = ip.toLowerCase();
    return entries.some((entry) => entry.trim().toLowerCase() === address);
}

function renderVisitor() {
    const alreadyAllowed = !!(visitorIp && settings && includesIp(settings.globalAllow, visitorIp));
    setText(byId("visitor-ip"), visitorIp || "—");
    i18n.set(visitorButton, message(alreadyAllowed ? "liveVisitorAlreadyAllowed" : "liveAllowVisitor"));
    visitorButton.disabled = !token || !visitorIp || !settings;
    visitorButton.setAttribute("aria-disabled", alreadyAllowed || visitorButton.disabled);
}

function showRevisionChange(revision, replacing) {
    const description = message("liveRevisionChanged");
    if (replacing !== "rule" && ruleDraft && ruleDraft.base.revision !== revision) {
        byId("rule-reload").hidden = false;
        if (byId("rule-error").hidden) showMessage(byId("rule-error"), description);
    }
    if (globalBase && globalBase.revision !== revision) {
        byId("global-reload").hidden = false;
        if (byId("global-error").hidden) showMessage(byId("global-error"), description);
    }
}

function fillListenAddress(select, selected = select.value, { blankLabel, savedAddress } = {}) {
    const available = new Set(listenAddresses);
    const values = new Set(available);
    if (savedAddress) values.add(savedAddress);
    if (selected) values.add(selected);
    const options = blankLabel ? ["", ...values] : [...values];
    const unlisted = (value) => !!value && available.size > 0 && !available.has(value);
    if (select.options.length !== options.length || options.some((value, index) => {
        const option = select.options[index];
        return value !== option.value || unlisted(value) !== option.hasAttribute("data-listen-unlisted");
    })) {
        select.replaceChildren(...options.map((value) => {
            const option = document.createElement("option");
            option.value = value;
            if (unlisted(value)) {
                option.setAttribute("data-listen-unlisted", "");
                i18n.set(option, message("unlistedListenAddress", { address: value }));
            } else if (value) option.textContent = value;
            else option.setAttribute("data-i18n", blankLabel);
            return option;
        }));
        if (blankLabel) i18n.apply(select);
    }
    if (select.value !== selected) select.value = selected;
}

function updateListenAddresses(addresses) {
    if (!Array.isArray(addresses)) return;
    const next = [...new Set(addresses.filter((address) => typeof address === "string" && address.trim()))];
    if (next.length === listenAddresses.length && next.every((address, index) => address === listenAddresses[index])) return;
    listenAddresses = next;
    if (ruleDialog.open) {
        const savedAddress = ruleDraft?.base.mappings.find((rule) => rule.id === ruleDraft.id)?.listenAddress;
        fillListenAddress(ruleForm.elements.listenAddress, undefined, { savedAddress });
    }
    document.dispatchEvent(new Event("portmap:listen-addresses-changed"));
}

function applySnapshot(result, replaceDraft = "", saved = false) {
    updateListenAddresses(result.listenAddresses);
    observeSavedRevision(result.settings);
    visitorIp = typeof result.visitorIp === "string" ? result.visitorIp : "";
    const pendingApiPort = result.pendingApiPort;
    const lookupNotice = result.apiStartupIssue ? backendError(result.apiStartupIssue)
        : typeof pendingApiPort === "string" && pendingApiPort ? message("livePendingLookup", { endpoint: pendingApiPort }) : "";
    showMessage(byId("pending-api-port"), lookupNotice);
    const globalEditing = globalDirty || globalFields.contains(document.activeElement);
    if (!settings || replaceDraft || saved || (!ruleDraft && !globalEditing)) {
        if (settings?.revision !== result.settings.revision) {
            settings = result.settings;
            renderRules(settings.mappings);
        }
        if (replaceDraft === "global" || (!globalEditing && globalBase?.revision !== settings.revision)) {
            populateGlobal();
        }
        byId("add-rule").disabled = false;
    }
    showRevisionChange(result.settings.revision, replaceDraft);
    renderStatus(result.statuses);
    renderVisitor();
    renderProbeButton();
}

async function refresh(manual = false, replaceDraft = "") {
    if (!token || dashboard.hidden || currentWrite || (authorizingWrite && !secondaryDialog.open)) return false;
    if (!manual && (document.hidden || currentRead)) return false;
    currentRead?.abort();
    const controller = new AbortController();
    currentRead = controller;

    try {
        const result = requireState(await request("/api/state", controller));
        if (currentRead !== controller) return false;
        applySnapshot(result, replaceDraft);
        setConnection("online", "liveOnline");
        showNotice();
        return true;
    } catch (error) {
        if (currentRead === controller) {
            if (error.status === 401) expireSession();
            else {
                setConnection("offline", "liveStatusRefreshFailed");
                showNotice(errorDescription(error));
            }
        }
        return false;
    } finally {
        if (currentRead === controller) currentRead = null;
    }
}

function save(body, label, { path = "/api/settings", method = "PUT", danger = false, promptAction = label, validate = requireState } = {}) {
    if (!token) return Promise.reject(new UiError(message("liveSessionExpired"), 401));
    if (currentWrite || authorizingWrite) return Promise.resolve(null);
    authorizingWrite = true;
    showFeedback();
    secondaryPassword.value = "";
    i18n.set(byId("secondary-message"), message("liveSecondaryPrompt", { action: promptAction }));
    i18n.set(secondarySubmit, label);
    secondarySubmit.classList.toggle("danger", danger);
    showMessage(secondaryError);

    return new Promise((resolve, reject) => {
        let result = null;
        let failure = null;

        async function submit(event) {
            event.preventDefault();
            if (currentWrite || !secondaryDialog.open || !secondaryPassword.value) return;
            if (!token) {
                failure = new UiError(message("liveSessionExpired"), 401);
                secondaryPassword.value = "";
                secondaryDialog.close();
                return;
            }

            currentRead?.abort();
            currentRead = null;
            const controller = new AbortController();
            currentWrite = controller;
            secondarySubmit.disabled = secondaryCancel.disabled = secondaryPassword.disabled = true;
            showMessage(secondaryError);
            const saving = request(path, controller, {
                method,
                body: { ...body, secondaryPassword: secondaryPassword.value }
            });
            secondaryPassword.value = "";

            try {
                const state = validate(await saving);
                if (currentWrite !== controller) return;
                result = state;
                setConnection("online", "liveOnline");
                showNotice();
                secondaryDialog.close();
            } catch (error) {
                if (currentWrite !== controller) return;
                if (error.status === 403 || error.status === 429) {
                    showMessage(secondaryError, error.status === 403
                        ? message("liveSecondaryInvalid", { detail: errorDescription(error) }) : message("liveSecondaryRateLimit"));
                } else {
                    if (error.status === 401) {
                        expireSession();
                        error.description = message("liveSessionExpired");
                    }
                    failure = error;
                    secondaryDialog.close();
                }
            } finally {
                if (currentWrite === controller) currentWrite = null;
                secondarySubmit.disabled = secondaryCancel.disabled = secondaryPassword.disabled = false;
                if (secondaryDialog.open) secondaryPassword.focus();
            }
        }

        secondaryForm.addEventListener("submit", submit);
        secondaryDialog.addEventListener("close", () => {
            secondaryForm.removeEventListener("submit", submit);
            secondaryPassword.value = "";
            showMessage(secondaryError);
            authorizingWrite = false;
            if (failure) reject(failure);
            else resolve(result);
        }, { once: true });
        secondaryDialog.showModal();
    });
}

function listFrom(value) {
    return value.split(/\r?\n/).map((line) => line.trim()).filter(Boolean);
}

function openRule(rule) {
    if (!settings || currentWrite || authorizingWrite || replacingDraft || ruleDialog.open) return;
    ruleDraft = { base: settings, id: rule?.id, opener: document.activeElement };
    const inputs = ruleForm.elements;
    inputs.name.value = rule?.name ?? "";
    inputs.enabled.checked = rule?.enabled ?? true;
    fillListenAddress(inputs.listenAddress, rule?.listenAddress ?? "127.0.0.1");
    inputs.listenPort.value = rule?.listenPort ?? "";
    inputs.targetHost.value = rule?.targetHost ?? "";
    inputs.targetPort.value = rule?.targetPort ?? "";
    inputs.allow.value = (rule?.allow ?? []).join("\n");
    inputs.deny.value = (rule?.deny ?? []).join("\n");
    inputs.maxConnections.value = rule?.maxConnections ?? 256;
    inputs.autoBanLimit.value = rule?.autoBanLimit ?? 0;
    inputs.autoBanMinutes.value = rule?.autoBanMinutes ?? 30;
    inputs.legacyXor.checked = rule?.legacyXor ?? false;
    for (const input of ruleFields.elements) i18n.set(input, "", "validity");
    i18n.set(byId("rule-title"), message(rule ? "liveEditRule" : "liveNewRule"));
    showMessage(byId("rule-error"));
    byId("rule-reload").hidden = true;
    ruleDialog.showModal();
}

function confirmAction(title, message, label, danger = false) {
    i18n.set(byId("confirm-title"), title);
    i18n.set(byId("confirm-message"), message);
    const submit = byId("confirm-submit");
    i18n.set(submit, label);
    submit.classList.toggle("danger", danger);
    confirmDialog.returnValue = "cancel";
    return new Promise((resolve) => {
        confirmDialog.addEventListener("close", () => resolve(confirmDialog.returnValue === "confirm"), { once: true });
        confirmDialog.showModal();
    });
}

function runSaveError(element, reload, error) {
    if (error.name === "AbortError") return;
    showMessage(element, errorDescription(error));
    if (error.status === 409) reload.hidden = false;
}

async function reloadDraft(kind) {
    if (currentWrite || authorizingWrite || replacingDraft || confirmDialog.open) return;
    const action = message("liveLoadLatest");
    const confirmed = await confirmAction(action, message("liveDiscardDraft"), action);
    if (!confirmed) return;
    const locked = kind === "rule" ? [ruleFields, byId("rule-cancel"), byId("rule-close")] : [globalFields];
    const reloadButton = byId(`${kind}-reload`);
    locked.push(byId(`${kind}-save`), reloadButton);
    replacingDraft = true;
    for (const element of locked) element.disabled = true;
    try {
        const applied = await refresh(true, kind);
        if (!applied && token) {
            showMessage(byId(`${kind}-error`), message("liveReloadDraftFailed", { detail: noticeMessage }));
        } else if (kind === "rule" && ruleDialog.open) {
            ruleDialog.close();
        }
    } finally {
        replacingDraft = false;
        for (const element of locked) element.disabled = false;
        byId("global-save").disabled = !globalDirty;
        if (!reloadButton.hidden) reloadButton.focus();
    }
}

loginForm.addEventListener("submit", (event) => {
    event.preventDefault();
    if (currentRead || !loginPassword.value) return;
    signIn(loginPassword.value);
    loginPassword.value = "";
});

byId("logout").addEventListener("click", signOut);
byId("retry").addEventListener("click", () => {
    if (!replacingDraft) refresh(true);
});
byId("add-rule").addEventListener("click", () => openRule());
byId("empty-add").addEventListener("click", () => openRule());
probeButton.addEventListener("click", probeTargets);
byId("rule-reload").addEventListener("click", () => reloadDraft("rule"));
byId("global-reload").addEventListener("click", () => reloadDraft("global"));
byId("rule-cancel").addEventListener("click", () => ruleDialog.close());
byId("rule-close").addEventListener("click", () => ruleDialog.close());

connectionsDialog.addEventListener("close", () => {
    if (connectionsDialog.open) return;
    const opener = selectedConnections?.opener;
    stopConnectionsRead();
    selectedConnections = null;
    connectionsList.replaceChildren();
    connectionsTable.hidden = true;
    showConnectionsMessage();
    if (!dashboard.hidden && opener && !opener.isConnected) byId("add-rule").focus();
});

secondaryCancel.addEventListener("click", () => {
    if (currentWrite) return;
    secondaryPassword.value = "";
    secondaryDialog.close();
});

secondaryDialog.addEventListener("cancel", (event) => {
    if (currentWrite) event.preventDefault();
    else secondaryPassword.value = "";
});

tabs.forEach((tab, index) => {
    tab.addEventListener("click", () => selectTab(index));
    tab.addEventListener("keydown", (event) => {
        const key = event.key;
        if (!["ArrowLeft", "ArrowRight", "Home", "End"].includes(key)) return;
        event.preventDefault();
        const step = key === "ArrowLeft" ? -1 : 1;
        const next = key === "Home" ? 0 : key === "End" ? tabs.length - 1 : (index + step + tabs.length) % tabs.length;
        selectTab(next, true);
    });
});

ruleDialog.addEventListener("cancel", (event) => {
    if (currentWrite || authorizingWrite || replacingDraft) event.preventDefault();
});

ruleDialog.addEventListener("close", () => {
    if (ruleDialog.open) return;
    const opener = ruleDraft?.opener;
    ruleDraft = null;
    if (dashboard.hidden) return;
    if (opener?.isConnected && !opener.closest("[hidden]")) opener.focus();
    else byId("add-rule").focus();
});

ruleForm.addEventListener("input", (event) => i18n.set(event.target, "", "validity"));
ruleForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!ruleDraft || currentWrite || authorizingWrite || replacingDraft) return;
    const fields = ruleForm.elements;
    for (const input of [fields.listenAddress, fields.targetHost]) {
        if (!input.value.trim()) {
            i18n.set(input, message("liveInputInvalid"), "validity");
            input.reportValidity();
            return;
        }
    }
    if (fields.autoBanMinutes.valueAsNumber <= 0) {
        i18n.set(fields.autoBanMinutes, message("liveBanDurationInvalid"), "validity");
        fields.autoBanMinutes.reportValidity();
        return;
    }

    const { id, base } = ruleDraft;
    const rule = {
        id: id ?? crypto.randomUUID(),
        name: fields.name.value.trim(),
        enabled: fields.enabled.checked,
        listenAddress: fields.listenAddress.value.trim(),
        listenPort: fields.listenPort.valueAsNumber,
        targetHost: fields.targetHost.value.trim(),
        targetPort: fields.targetPort.valueAsNumber,
        allow: listFrom(fields.allow.value),
        deny: listFrom(fields.deny.value),
        autoBanLimit: fields.autoBanLimit.valueAsNumber,
        autoBanMinutes: fields.autoBanMinutes.valueAsNumber,
        maxConnections: fields.maxConnections.valueAsNumber,
        legacyXor: fields.legacyXor.checked
    };
    const mappings = id ? base.mappings.map((existing) => existing.id === id ? rule : existing) : [...base.mappings, rule];
    showMessage(byId("rule-error"));
    const locked = [ruleFields, byId("rule-save"), byId("rule-cancel"), byId("rule-close"), byId("rule-reload")];
    for (const element of locked) element.disabled = true;
    try {
        const result = await save({ settings: { ...base, mappings } }, message("liveSaveRule"));
        if (!result) return;
        ruleDraft.base = result.settings;
        applySnapshot(result, "", true);
        ruleDialog.close();
        showFeedback(message(id ? "liveRuleUpdated" : "liveRuleCreated"));
    } catch (error) {
        runSaveError(byId("rule-error"), byId("rule-reload"), error);
    } finally {
        for (const element of locked) element.disabled = false;
        if (ruleDialog.open) byId("rule-save").focus();
    }
});

ruleList.addEventListener("click", async (event) => {
    const button = event.target.closest("button[data-action]");
    if (!button || currentWrite || authorizingWrite || replacingDraft || confirmDialog.open) return;
    const base = settings;
    const id = button.closest("tr").dataset.id;
    const rule = base.mappings.find((entry) => entry.id === id);
    if (!rule) return;

    const action = button.dataset.action;
    if (action === "connections") {
        openConnections(rule, button);
        return;
    }
    if (action === "edit") {
        openRule(rule);
        return;
    }
    const actionLabel = action === "delete" ? "liveDeleteRule" : rule.enabled ? "liveDisableRule" : "liveEnableRule";
    const label = message(actionLabel);
    if (action === "delete" && !await confirmAction(label, message("liveDeleteConfirmation", { name: ruleName(rule) }), label, true)) return;
    if (currentWrite || authorizingWrite) return;

    const mappings = action === "delete" ? base.mappings.filter((entry) => entry.id !== id) :
        base.mappings.map((entry) => entry.id === id ? { ...entry, enabled: !entry.enabled } : entry);
    try {
        const result = await save({ settings: { ...base, mappings } }, label, { danger: action === "delete" });
        if (!result) return;
        applySnapshot(result, "", true);
        showFeedback(message(action === "delete" ? "liveRuleDeleted" : rule.enabled ? "liveRuleDisabled" : "liveRuleEnabled"));
        if (action === "delete") byId("add-rule").focus();
    } catch (error) {
        if (error.name === "AbortError") return;
        showFeedback(errorDescription(error), true);
        if (error.status === 409) refresh(true);
    }
});

globalForm.addEventListener("input", () => {
    globalDirty = true;
    byId("global-save").disabled = false;
});

visitorButton.addEventListener("click", async () => {
    if (visitorButton.getAttribute("aria-disabled") === "true" || currentWrite || authorizingWrite || replacingDraft) return;
    const base = settings;
    const ip = visitorIp;
    try {
        const result = await save({ settings: { ...base, globalAllow: [...base.globalAllow, ip] } }, message("liveAllowVisitor"));
        if (!result) return;
        if (globalDirty) {
            const input = globalForm.elements.globalAllow;
            if (!includesIp(listFrom(input.value), ip)) {
                const separator = input.value && !input.value.endsWith("\n") ? "\n" : "";
                input.value += separator + ip;
            }
            if (globalBase.revision === base.revision) globalBase = result.settings;
        }
        applySnapshot(result, "", true);
        showFeedback(message("liveVisitorAllowed", { ip }));
    } catch (error) {
        if (error.name === "AbortError") return;
        showFeedback(errorDescription(error), true);
        if (error.status === 409) refresh(true);
    }
});

globalForm.addEventListener("submit", async (event) => {
    event.preventDefault();
    if (!globalDirty || currentWrite || authorizingWrite || replacingDraft) return;
    const fields = globalForm.elements;
    const draft = {
        ...globalBase,
        globalAllow: listFrom(fields.globalAllow.value),
        globalDeny: listFrom(fields.globalDeny.value),
        idleTimeoutSeconds: fields.idleTimeoutSeconds.valueAsNumber
    };
    globalFields.disabled = true;
    byId("global-save").disabled = true;
    byId("global-reload").disabled = true;
    showMessage(byId("global-error"));
    try {
        const result = await save({ settings: draft }, message("liveSaveGlobal"));
        if (!result) return;
        applySnapshot(result, "global", true);
        showFeedback(message("liveGlobalSaved"));
    } catch (error) {
        runSaveError(byId("global-error"), byId("global-reload"), error);
    } finally {
        globalFields.disabled = false;
        byId("global-save").disabled = !globalDirty;
        byId("global-reload").disabled = false;
        if (globalDirty && !globalPanel.hidden) byId("global-save").focus();
    }
});

document.addEventListener("visibilitychange", () => {
    if (document.hidden) {
        stopTrafficRead();
        stopConnectionsRead();
    } else {
        refresh();
        pollLiveData();
    }
});
setInterval(refresh, refreshInterval);
setInterval(pollLiveData, liveRefreshInterval);

async function readAdminData(path, controller = new AbortController()) {
    const bearer = token;
    if (!bearer) throw new UiError(message("liveSessionExpired"), 401);
    try {
        return await request(path, controller, { bearer });
    } catch (error) {
        if (error.status === 401) {
            if (token === bearer) expireSession();
            throw new UiError(message("liveSessionExpired"), 401);
        }
        throw error;
    }
}

globalThis.portMapAdmin = {
    fillListenAddress,
    loadServiceSettings() {
        return readAdminData("/api/service-settings");
    },
    saveServiceSettings(body) {
        return save(body, message("serviceSettings"), { path: "/api/service-settings", validate: (result) => result });
    },
    loadApiKeys(controller) {
        return readAdminData("/api/api-keys", controller);
    },
    createApiKey(name) {
        return save({ name }, message("apiKeyCreate"), { path: "/api/api-keys", method: "POST", validate: (result) => result });
    },
    revokeApiKey(id, name) {
        return save({}, message("apiKeyRevoke"), {
            path: `/api/api-keys/${encodeURIComponent(id)}`, method: "DELETE", danger: true,
            promptAction: message("apiKeyRevokeNamed", { name }), validate: () => true
        });
    },
    bindText: i18n.set,
    errorDescription
};

token = readToken();
if (token) signIn();
else showLogin();
