"use strict";

(() => {
    const locales = ["en", "fr", "ja", "ko", "zh-CN", "zh-TW", "it", "es"];
    const labels = {
        apiKeysTitle: ["API Keys", "Clés API", "API キー", "API 키", "API Key", "API 金鑰", "Chiavi API", "Claves de API"],
        apiKeysIntro: [
            "Create separate keys for applications that call the management API. Revoking a key removes access for every application using it.",
            "Créez des clés distinctes pour les applications qui utilisent l’API d’administration. Révoquer une clé retire l’accès à toutes les applications qui l’utilisent.",
            "管理 API を呼び出すアプリケーションごとにキーを作成できます。キーを取り消すと、そのキーを使用するすべてのアプリケーションのアクセス権が失われます。",
            "관리 API를 호출하는 애플리케이션별로 키를 만드세요. 키를 취소하면 해당 키를 사용하는 모든 애플리케이션의 접근 권한이 사라집니다.",
            "为调用管理 API 的程序创建独立密钥。撤销后，使用该密钥的程序将失去访问权限。",
            "為呼叫管理 API 的應用程式建立獨立金鑰。撤銷後，使用此金鑰的應用程式將失去存取權限。",
            "Crea chiavi distinte per le applicazioni che usano l’API di amministrazione. Revocare una chiave rimuove l’accesso a tutte le applicazioni che la usano.",
            "Crea claves independientes para las aplicaciones que usan la API de administración. Revocar una clave retira el acceso a todas las aplicaciones que la usan."
        ],
        apiKeyName: ["Key name", "Nom de la clé", "キー名", "키 이름", "密钥名称", "金鑰名稱", "Nome della chiave", "Nombre de la clave"],
        apiKeyNameInvalid: ["Enter a key name of up to 80 characters.", "Saisissez un nom de clé de 80 caractères maximum.", "80 文字以内でキー名を入力してください。", "80자 이하로 키 이름을 입력하세요.", "请输入密钥名称，最多 80 个字符。", "請輸入金鑰名稱，最多 80 個字元。", "Inserisci un nome per la chiave di massimo 80 caratteri.", "Introduce un nombre de clave de hasta 80 caracteres."],
        apiKeyCreate: ["Create API key", "Créer une clé API", "API キーを作成", "API 키 만들기", "创建 API Key", "建立 API 金鑰", "Crea chiave API", "Crear clave de API"],
        apiKeyNew: ["New API key", "Nouvelle clé API", "新しい API キー", "새 API 키", "新 API Key", "新 API 金鑰", "Nuova chiave API", "Nueva clave de API"],
        apiKeyOnce: [
            "Copy and store this key securely now. This is the only time it is displayed.",
            "Copiez cette clé et conservez-la en lieu sûr. Elle s’affiche une seule fois.",
            "今すぐキーをコピーして安全に保管してください。キーが表示されるのは今回だけです。",
            "지금 키를 복사하여 안전하게 보관하세요. 키는 이번 한 번만 표시됩니다.",
            "请立即复制并妥善保存。页面只显示这一次。",
            "請立即複製並妥善保存。頁面只顯示這一次。",
            "Copia subito la chiave e conservala al sicuro. Viene mostrata una sola volta.",
            "Copia la clave ahora y guárdala de forma segura. Solo se muestra una vez."
        ],
        apiKeyCopy: ["Copy", "Copier", "コピー", "복사", "复制", "複製", "Copia", "Copiar"],
        apiKeyCopied: ["API key copied.", "Clé API copiée.", "API キーをコピーしました。", "API 키를 복사했습니다.", "已复制 API Key。", "已複製 API 金鑰。", "Chiave API copiata.", "Clave de API copiada."],
        apiKeyCopyManually: ["The key is selected. Use your device’s Copy command.", "La clé est sélectionnée. Utilisez la commande Copier de votre appareil.", "キーを選択しました。端末のコピー機能を使ってください。", "키를 선택했습니다. 기기의 복사 기능을 사용하세요.", "已选中密钥。请使用设备的复制命令。", "已選取金鑰。請使用裝置的複製指令。", "La chiave è selezionata. Usa il comando Copia del dispositivo.", "La clave está seleccionada. Usa el comando Copiar de tu dispositivo."],
        apiKeyList: ["Created keys", "Clés créées", "作成済みのキー", "생성된 키", "已创建的密钥", "已建立的金鑰", "Chiavi create", "Claves creadas"],
        apiKeyReload: ["Refresh list", "Actualiser la liste", "一覧を更新", "목록 새로 고침", "刷新列表", "重新整理清單", "Aggiorna elenco", "Actualizar lista"],
        apiKeyLoading: ["Loading API keys…", "Chargement des clés API…", "API キーを読み込み中…", "API 키를 불러오는 중…", "正在加载 API Key…", "正在載入 API 金鑰…", "Caricamento delle chiavi API…", "Cargando claves de API…"],
        apiKeyEmpty: ["There are no API keys yet.", "Aucune clé API pour le moment.", "API キーがありません。", "API 키가 없습니다.", "还没有 API Key。", "尚無 API 金鑰。", "Non ci sono ancora chiavi API.", "Aún no hay claves de API."],
        apiKeyCreatedAt: ["Created", "Création", "作成日時", "만든 날짜", "创建时间", "建立時間", "Creazione", "Fecha de creación"],
        apiKeyRevoke: ["Revoke", "Révoquer", "取り消す", "취소", "撤销", "撤銷", "Revoca", "Revocar"],
        apiKeyRevokeNamed: ["Revoke API key {name}", "Révoquer la clé API {name}", "API キー「{name}」を取り消す", "API 키 {name} 취소", "撤销 API Key {name}", "撤銷 API 金鑰 {name}", "Revoca la chiave API {name}", "Revocar la clave de API {name}"],
        apiKeyRevoked: ["API key revoked.", "Clé API révoquée.", "API キーを取り消しました。", "API 키를 취소했습니다.", "已撤销 API Key。", "已撤銷 API 金鑰。", "Chiave API revocata.", "Clave de API revocada."],
        apiKeyInvalidData: ["The service returned invalid API key data.", "Le service a renvoyé des données de clé API invalides.", "サービスから無効な API キーデータが返されました。", "서비스에서 잘못된 API 키 데이터를 반환했습니다.", "服务返回的 API Key 数据无效。", "服務傳回的 API 金鑰資料無效。", "Il servizio ha restituito dati di chiave API non validi.", "El servicio devolvió datos de clave de API no válidos."],
        apiKeyUsage: ["Management API example", "Exemple d’API d’administration", "管理 API の例", "관리 API 예제", "管理 API 调用示例", "管理 API 呼叫範例", "Esempio di API di amministrazione", "Ejemplo de la API de administración"],
        apiKeyUsageIntro: [
            "Send the example request to the address and port of the active API access endpoint. Pass the API key in the X-API-Key header. See Service settings for the active endpoint and the full API reference.",
            "Envoyez la requête d’exemple à l’adresse et au port du point d’accès actif à l’API. Transmettez la clé dans l’en-tête X-API-Key. Consultez les paramètres du service pour connaître le point d’accès actif et lire la référence complète.",
            "例のリクエストは、現在有効な API アクセスエンドポイントのアドレスとポートに送信します。API キーは X-API-Key ヘッダーに指定します。現在の接続先と詳しい API リファレンスはサービス設定をご覧ください。",
            "예제 요청을 현재 활성 API 접속 엔드포인트의 주소와 포트로 보내세요. X-API-Key 헤더에 API 키를 넣으세요. 활성 엔드포인트와 전체 API 문서는 서비스 설정에서 확인하세요.",
            "请向当前生效的 API 访问接口 的地址和端口发送示例请求，并在 X-API-Key 请求头中提供密钥。当前生效的接口地址和完整调用说明见服务设置。",
            "請向目前生效的 API 存取介面 的位址和連接埠傳送範例請求，並在 X-API-Key 請求標頭中提供金鑰。目前生效的介面位址和完整呼叫說明請參閱服務設定。",
            "Invia la richiesta di esempio all’indirizzo e alla porta dell’endpoint attivo di accesso all’API. Invia la chiave nell’intestazione X-API-Key. Consulta le impostazioni del servizio per l’endpoint attivo e la documentazione completa.",
            "Envía la solicitud de ejemplo a la dirección y el puerto del punto de acceso activo de la API. Incluye la clave en la cabecera X-API-Key. Consulta los ajustes del servicio para ver el punto de acceso activo y la referencia completa."
        ],
        apiKeyUsageRequest: ["Example request", "Exemple de requête", "リクエスト例", "요청 예제", "请求示例", "請求範例", "Esempio di richiesta", "Ejemplo de solicitud"]
    };
    for (const [index, locale] of locales.entries()) {
        Object.assign(globalThis.portMapUiMessages[locale], Object.fromEntries(
            Object.entries(labels).map(([key, values]) => [key, values[index]])));
    }

    const byId = (id) => document.getElementById(id);
    const i18n = globalThis.portMapI18n;
    const admin = globalThis.portMapAdmin;
    const panel = byId("api-keys-panel");
    const form = byId("api-key-form");
    const nameInput = byId("api-key-name");
    const create = byId("api-key-create");
    const reload = byId("api-key-reload");
    const table = byId("api-key-table");
    const rows = byId("api-key-rows");
    const reveal = byId("api-key-reveal");
    const secret = byId("api-key-secret");
    const copy = byId("api-key-copy");
    const copyFeedback = byId("api-key-copy-feedback");
    const feedback = byId("api-key-feedback");
    let keys = new Map();
    let loaded = false;
    let operation = null;
    let revealedId = null;

    i18n.apply(byId("api-keys-tab"));
    i18n.apply(panel);

    function showFeedback(value, isError = false) {
        feedback.dataset.error = String(isError);
        feedback.hidden = !value;
        i18n.set(feedback, value);
    }

    function showCopyFeedback(value) {
        copyFeedback.hidden = !value;
        i18n.set(copyFeedback, value);
    }

    function clearSecret() {
        revealedId = null;
        secret.value = "";
        reveal.hidden = true;
        showCopyFeedback(null);
    }

    function updateControls() {
        const busy = operation !== null;
        nameInput.disabled = busy;
        create.disabled = busy || !loaded;
        reload.disabled = busy;
        for (const button of rows.querySelectorAll("button")) button.disabled = busy;
    }

    function stopView() {
        operation?.controller?.abort();
        operation = null;
        clearSecret();
        updateControls();
    }

    function metadata(record) {
        if (typeof record?.id !== "string" || !record.id || typeof record.name !== "string" ||
            (typeof record.createdAt !== "string" && typeof record.createdAt !== "number")) return null;
        const createdAt = new Date(record.createdAt);
        return Number.isFinite(createdAt.getTime()) ? { id: record.id, name: record.name, createdAt } : null;
    }

    function renderKeys() {
        const template = byId("api-key-row");
        rows.replaceChildren(...Array.from(keys.values(), (key) => {
            const row = template.content.firstElementChild.cloneNode(true);
            row.querySelector(".api-key-name").textContent = key.name;
            row.querySelector(".api-key-id").textContent = key.id;
            i18n.set(row.querySelector(".api-key-created"), () => new Intl.DateTimeFormat(document.documentElement.lang, {
                dateStyle: "medium", timeStyle: "short"
            }).format(key.createdAt));
            const button = row.querySelector("button");
            button.disabled = operation !== null;
            i18n.set(button, ["apiKeyRevokeNamed", { name: key.name }], "aria-label");
            i18n.apply(row);
            button.addEventListener("click", () => revoke(key, button));
            return row;
        }));
        table.hidden = keys.size === 0;
        byId("api-key-empty").hidden = !loaded || keys.size !== 0;
    }

    async function run(task, focusAfter, controller = null) {
        if (operation || panel.hidden) return;
        const current = { controller };
        operation = current;
        showFeedback(null);
        updateControls();
        try {
            await task(current);
        } catch (error) {
            if (operation === current) showFeedback(admin.errorDescription(error), true);
        } finally {
            if (operation === current) {
                operation = null;
                updateControls();
                if (document.activeElement === document.body) (focusAfter?.isConnected ? focusAfter : reload).focus();
            }
        }
    }

    function loadKeys() {
        if (operation) return;
        clearSecret();
        const controller = new AbortController();
        return run(async (current) => {
            if (!loaded) showFeedback(["apiKeyLoading"]);
            const result = await admin.loadApiKeys(controller);
            if (operation !== current) return;
            const records = Array.isArray(result?.keys) ? result.keys.map(metadata) : null;
            if (!records || records.some((record) => !record) || new Set(records.map((record) => record.id)).size !== records.length) {
                showFeedback(["apiKeyInvalidData"], true);
                return;
            }
            keys = new Map(records.map((record) => [record.id, record]));
            loaded = true;
            renderKeys();
            showFeedback(null);
        }, reload, controller);
    }

    function revoke(key, button) {
        void run(async (current) => {
            if (!await admin.revokeApiKey(key.id, key.name) || operation !== current) return;
            keys.delete(key.id);
            if (revealedId === key.id) clearSecret();
            renderKeys();
            showFeedback(["apiKeyRevoked"]);
        }, button);
    }

    form.addEventListener("submit", (event) => {
        event.preventDefault();
        if (!loaded || operation) return;
        const name = nameInput.value.trim();
        if (!name || name.length > 80) {
            showFeedback(["apiKeyNameInvalid"], true);
            nameInput.focus();
            return;
        }
        void run(async (current) => {
            const created = await admin.createApiKey(name);
            if (!created || operation !== current) return;
            const key = metadata(created);
            if (!key || typeof created.key !== "string" || !created.key) {
                showFeedback(["apiKeyInvalidData"], true);
                return;
            }
            keys.delete(key.id);
            keys = new Map([[key.id, key], ...keys]);
            renderKeys();
            nameInput.value = "";
            clearSecret();
            revealedId = key.id;
            secret.value = created.key;
            reveal.hidden = false;
            copy.focus();
        }, nameInput);
    });

    copy.addEventListener("click", async () => {
        if (!secret.value) return;
        const id = revealedId;
        try {
            await navigator.clipboard.writeText(secret.value);
            if (revealedId === id) showCopyFeedback(["apiKeyCopied"]);
        } catch {
            if (revealedId !== id) return;
            secret.focus();
            secret.select();
            showCopyFeedback(["apiKeyCopyManually"]);
        }
    });
    byId("api-key-dismiss").addEventListener("click", () => {
        clearSecret();
        nameInput.focus();
    });
    reload.addEventListener("click", loadKeys);
    document.addEventListener("portmap:api-keys-open", loadKeys);
    document.addEventListener("portmap:api-keys-close", stopView);
    document.addEventListener("portmap:session-ended", () => {
        loaded = false;
        keys.clear();
        form.reset();
        stopView();
        renderKeys();
        showFeedback(null);
    });
    window.addEventListener("pagehide", stopView);
    window.addEventListener("pageshow", (event) => { if (event.persisted && !panel.hidden) loadKeys(); });
})();
