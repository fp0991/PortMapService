(() => {
    const locales = ["en", "fr", "ja", "ko", "zh-CN", "zh-TW", "it", "es"];
    const labels = {
        serviceHelp: [
            "Configure the admin listener, the separate API access endpoint, and the admin passwords.",
            "Configurez l’écoute de la console d’administration, le point d’accès distinct à l’API et les mots de passe d’administration.",
            "管理画面の待ち受け先、独立した API アクセスエンドポイント、管理用パスワードを設定します。",
            "관리 콘솔의 수신 주소, 별도의 API 접속 엔드포인트와 관리 비밀번호를 설정합니다.",
            "配置管理后台的监听地址和端口、独立的 API 访问接口，以及管理密码。",
            "設定管理後台的監聽位址和連接埠、獨立的 API 存取介面，以及管理密碼。",
            "Configura l’ascolto della console di amministrazione, l’endpoint separato di accesso all’API e le password di amministrazione.",
            "Configura la escucha de la consola de administración, el punto de acceso independiente a la API y las contraseñas de administración."
        ],
        serviceActive: ["Currently active", "Actuellement en service", "現在有効な設定", "현재 사용 중", "当前生效", "目前生效", "Attualmente attivo", "Configuración activa"],
        serviceSaved: ["Saved for the next start", "Enregistré pour le prochain démarrage", "次回起動時の保存設定", "다음 시작 시 적용", "重启后使用的配置", "重新啟動後使用的設定", "Salvato per il prossimo avvio", "Configuración para el próximo inicio"],
        serviceAdmin: ["Admin interface", "Interface d’administration", "管理画面", "관리 화면", "管理后台", "管理後台", "Interfaccia di amministrazione", "Interfaz de administración"],
        serviceApi: ["API access endpoint", "Point d’accès à l’API", "API アクセスエンドポイント", "API 접속 엔드포인트", "API 访问接口", "API 存取介面", "Endpoint di accesso all’API", "Punto de acceso a la API"],
        serviceAdminApiHelp: [
            "This address and port serve the admin console and its session APIs, including API key creation and revocation.",
            "Cette adresse et ce port sont utilisés par la console et les API avec session d’administration, notamment pour créer et révoquer des clés API.",
            "このアドレスとポートは管理画面と管理セッション API で使用します。API キーの発行と失効もここで行います。",
            "이 주소와 포트는 관리 콘솔과 관리자 세션 API에서 사용합니다. API 키 생성과 폐기도 여기에서 이루어집니다.",
            "管理后台及其会话接口使用此地址和端口，包括 API Key 的创建和撤销。",
            "管理後台及其工作階段介面使用此位址和連接埠，包括 API 金鑰的建立和撤銷。",
            "Questo indirizzo e questa porta servono la console e le API di sessione di amministrazione, incluse la creazione e la revoca delle chiavi API.",
            "Esta dirección y este puerto sirven a la consola y a sus API de sesión, incluidas la creación y la revocación de claves de API."
        ],
        serviceApiPair: ["Select a listen IP and enter a port, or leave both fields empty.", "Sélectionnez une IP d’écoute et saisissez un port, ou laissez les deux champs vides.", "待ち受け IP を選んでポートを入力するか、両方とも空欄にしてください。", "수신 IP를 선택하고 포트를 입력하거나 두 필드를 모두 비워 두세요.", "请选择监听 IP 并填写端口，或将两项都留空。", "請選擇監聽 IP 並填寫連接埠，或將兩項都留空。", "Seleziona un IP di ascolto e inserisci una porta, oppure lascia vuoti entrambi i campi.", "Selecciona una IP de escucha e introduce un puerto, o deja ambos campos vacíos."],
        serviceApiConfigurationHelp: [
            "This endpoint serves the management API, which requires the X-API-Key header, and original client IP and source port lookup, which requires no authentication. Leave both fields empty to leave the endpoint unconfigured.",
            "Ce point d’accès dessert l’API d’administration, qui exige l’en-tête X-API-Key, et la recherche de l’IP et du port source du client d’origine, qui ne nécessite aucune authentification. Laissez les deux champs vides pour ne pas configurer ce point d’accès.",
            "このエンドポイントは管理 API と、元のクライアントの IP および送信元ポートの照会を提供します。管理 API には X-API-Key ヘッダーが必要です。照会に認証は不要です。設定しない場合は両方を空欄にします。",
            "이 엔드포인트는 X-API-Key 헤더가 필요한 관리 API와 인증 없이 원래 클라이언트의 IP 및 출발지 포트를 확인하는 조회 API를 제공합니다. 설정하지 않으려면 두 필드를 모두 비워 두세요.",
            "此接口同时提供管理 API 和真实客户端 IP、源端口查询。调用管理 API 时需要 X-API-Key 请求头，查询无需鉴权。两项都留空表示不配置此接口。",
            "此介面同時提供管理 API 和原始用戶端 IP、來源連接埠查詢。呼叫管理 API 時需要 X-API-Key 請求標頭，查詢無需驗證。兩項都留空表示不設定此介面。",
            "Questo endpoint offre l’API di amministrazione, che richiede l’intestazione X-API-Key, e la ricerca di IP e porta di origine del client, che non richiede autenticazione. Lascia vuoti entrambi i campi per non configurare l’endpoint.",
            "Este punto de acceso ofrece la API de administración, que requiere la cabecera X-API-Key, y la consulta de IP y puerto de origen del cliente, que no requiere autenticación. Deja ambos campos vacíos si no quieres configurar el punto de acceso."
        ],
        serviceApiNotConfigured: ["Not configured", "Non configurée", "未設定", "미구성", "未配置", "未設定", "Non configurata", "Sin configurar"],
        serviceApiNotListening: ["Inactive", "Inactive", "待ち受け停止中", "수신 중지", "未监听", "未監聽", "Inattiva", "Inactiva"],
        serviceAddress: ["Listen IP", "IP d’écoute", "待ち受け IP", "수신 IP", "监听 IP", "監聽 IP", "IP di ascolto", "IP de escucha"],
        servicePort: ["TCP port", "Port TCP", "TCP ポート", "TCP 포트", "TCP 端口", "TCP 連接埠", "Porta TCP", "Puerto TCP"],
        serviceWildcard: ["Select a local IPv4 or IPv6 address. Select 0.0.0.0 to listen on all IPv4 interfaces.", "Sélectionnez une adresse IPv4 ou IPv6 locale. Sélectionnez 0.0.0.0 pour écouter sur toutes les interfaces IPv4.", "ローカルの IPv4 または IPv6 アドレスを選択します。すべての IPv4 インターフェースで待ち受ける場合は 0.0.0.0 を選択します。", "로컬 IPv4 또는 IPv6 주소를 선택하세요. 모든 IPv4 인터페이스에서 수신하려면 0.0.0.0을 선택하세요.", "选择本机 IPv4 或 IPv6 地址。选择 0.0.0.0 可监听所有 IPv4 接口。", "選擇本機 IPv4 或 IPv6 位址。選擇 0.0.0.0 可監聽所有 IPv4 介面。", "Seleziona un indirizzo IPv4 o IPv6 locale. Seleziona 0.0.0.0 per ascoltare su tutte le interfacce IPv4.", "Selecciona una dirección IPv4 o IPv6 local. Selecciona 0.0.0.0 para escuchar en todas las interfaces IPv4."],
        servicePasswords: ["Passwords", "Mots de passe", "パスワード", "비밀번호", "管理密码", "管理密碼", "Password", "Contraseñas"],
        servicePasswordsHelp: ["Leave a password field empty to keep that password. The two passwords must be different.", "Laissez un champ de mot de passe vide pour le conserver. Les deux mots de passe doivent être différents.", "変更しないパスワードは空欄にします。2 つのパスワードには異なる値を指定してください。", "변경하지 않을 비밀번호는 비워 두세요. 두 비밀번호는 서로 달라야 합니다.", "留空可保留对应密码。两套密码必须不同。", "留空可保留對應密碼。兩組密碼必須不同。", "Lascia vuoto un campo per mantenere la password. Le due password devono essere diverse.", "Deja un campo vacío para conservar su contraseña. Las dos contraseñas deben ser diferentes."],
        serviceLoginPassword: ["New login password", "Nouveau mot de passe de connexion", "新しいログインパスワード", "새 로그인 비밀번호", "新登录密码", "新登入密碼", "Nuova password di accesso", "Nueva contraseña de inicio de sesión"],
        serviceSecondaryPassword: ["New secondary password", "Nouveau mot de passe secondaire", "新しい二次パスワード", "새 2차 비밀번호", "新二级密码", "新二級密碼", "Nuova password secondaria", "Nueva contraseña secundaria"],
        serviceRestart: ["Restart PortMapService to apply saved listener and password changes.", "Redémarrez PortMapService pour appliquer les modifications d’écoute et de mots de passe enregistrées.", "保存した待ち受け先とパスワードの変更は、PortMapService の再起動後に反映されます。", "저장한 수신 주소와 비밀번호를 적용하려면 PortMapService를 다시 시작하세요.", "监听地址和密码的修改在重启 PortMapService 后生效。", "監聽位址和密碼的修改在重新啟動 PortMapService 後生效。", "Riavvia PortMapService per applicare le modifiche salvate ai listener e alle password.", "Reinicia PortMapService para aplicar los cambios guardados de las escuchas y contraseñas."],
        servicePasswordPending: ["New passwords are saved and will take effect after restart.", "Les nouveaux mots de passe sont enregistrés et seront actifs après le redémarrage.", "新しいパスワードは保存済みで、再起動後に有効になります。", "새 비밀번호가 저장되었으며 다시 시작한 후 적용됩니다.", "新密码已保存，重启后生效。", "新密碼已儲存，重新啟動後生效。", "Le nuove password sono state salvate e saranno attive dopo il riavvio.", "Las nuevas contraseñas se han guardado y se aplicarán después de reiniciar."],
        serviceSave: ["Save service settings", "Enregistrer les paramètres du service", "サービス設定を保存", "서비스 설정 저장", "保存服务设置", "儲存服務設定", "Salva le impostazioni del servizio", "Guardar la configuración del servicio"],
        serviceSavedMessage: ["Service settings saved.", "Paramètres du service enregistrés.", "サービス設定を保存しました。", "서비스 설정을 저장했습니다.", "服务设置已保存。", "服務設定已儲存。", "Impostazioni del servizio salvate.", "Configuración del servicio guardada."],
        serviceReload: ["Reload saved settings", "Recharger les paramètres enregistrés", "保存済み設定を再読み込み", "저장된 설정 다시 불러오기", "加载已保存设置", "載入已儲存設定", "Ricarica le impostazioni salvate", "Volver a cargar la configuración guardada"]
    };
    for (const [index, locale] of locales.entries()) {
        Object.assign(globalThis.portMapUiMessages[locale], Object.fromEntries(
            Object.entries(labels).map(([key, values]) => [key, values[index]])));
    }

    const panel = document.getElementById("service-panel");
    const i18n = globalThis.portMapI18n;
    const admin = globalThis.portMapAdmin;
    panel.innerHTML = `
        <h2 data-i18n="serviceSettings"></h2>
        <p class="muted" data-i18n="serviceHelp"></p>
        <div class="form-grid form-section">
            <div><h3 data-i18n="serviceActive"></h3><dl>
                <dt data-i18n="serviceAdmin"></dt><dd id="service-active-admin" class="endpoint">—</dd>
                <dt data-i18n="serviceApi"></dt><dd id="service-active-api" class="endpoint">—</dd>
            </dl></div>
            <div><h3 data-i18n="serviceSaved"></h3><dl>
                <dt data-i18n="serviceAdmin"></dt><dd id="service-saved-admin" class="endpoint">—</dd>
                <dt data-i18n="serviceApi"></dt><dd id="service-saved-api" class="endpoint">—</dd>
            </dl></div>
        </div>
        <p class="notice" data-i18n="serviceRestart"></p>
        <p id="service-password-pending" class="notice" data-i18n="servicePasswordPending" hidden></p>
        <form id="service-form" novalidate>
            <fieldset id="service-fields" disabled>
                <div class="form-section">
                    <h3 data-i18n="serviceAdmin"></h3>
                    <div class="form-grid">
                        <label class="field"><span data-i18n="serviceAddress"></span><select name="adminAddress" aria-describedby="service-admin-api-help" required></select></label>
                        <label class="field"><span data-i18n="servicePort"></span><input name="adminPort" type="number" min="1" max="65535" step="1" aria-describedby="service-admin-api-help" required></label>
                    </div>
                    <p id="service-admin-api-help" class="help" data-i18n="serviceAdminApiHelp"></p>
                    <p class="help" data-i18n="serviceWildcard"></p>
                </div>
                <div class="form-section">
                    <h3 data-i18n="serviceApi"></h3>
                    <div id="service-api-fields" class="form-grid">
                        <label class="field"><span data-i18n="serviceAddress"></span><select name="apiAddress" aria-describedby="service-api-help"></select></label>
                        <label class="field"><span data-i18n="servicePort"></span><input name="apiPort" type="number" min="1" max="65535" step="1" aria-describedby="service-api-help"></label>
                    </div>
                    <p id="service-api-help" class="help" data-i18n="serviceApiConfigurationHelp"></p>
                </div>
                <div class="form-section">
                    <h3 data-i18n="servicePasswords"></h3>
                    <p class="help" data-i18n="servicePasswordsHelp"></p>
                    <div class="form-grid">
                        <label class="field"><span data-i18n="serviceLoginPassword"></span><input name="loginPassword" type="password" autocomplete="new-password" maxlength="1024"></label>
                        <label class="field"><span data-i18n="serviceSecondaryPassword"></span><input name="newSecondaryPassword" type="password" autocomplete="new-password" maxlength="1024"></label>
                    </div>
                </div>
            </fieldset>
            <p id="service-feedback" class="feedback" role="status" hidden></p>
            <div class="form-actions">
                <button type="button" id="service-reload" class="button secondary" data-i18n="serviceReload"></button>
                <button type="submit" id="service-save" class="button primary" data-i18n="serviceSave" disabled></button>
            </div>
        </form>
        <div id="service-api-docs"></div>`;
    i18n.apply(panel);

    const byId = (id) => document.getElementById(id);
    const form = byId("service-form");
    const input = form.elements;
    const fieldset = byId("service-fields");
    const reload = byId("service-reload");
    const save = byId("service-save");
    const feedback = byId("service-feedback");
    let current = null;
    let dirty = false;
    let operation = null;

    const endpoint = (address, port) => address?.includes(":") ? `[${address}]:${port}` : `${address}:${port}`;
    function fillServiceAddresses(adminAddress = input.adminAddress.value, apiAddress = input.apiAddress.value) {
        admin.fillListenAddress(input.adminAddress, adminAddress, { savedAddress: current?.adminAddress });
        admin.fillListenAddress(input.apiAddress, apiAddress, { blankLabel: "serviceApiNotConfigured", savedAddress: current?.apiAddress });
    }

    function message(descriptor, isError = false) {
        feedback.hidden = !descriptor;
        feedback.dataset.error = String(isError);
        admin.bindText(feedback, descriptor || "");
    }

    function updateControls() {
        fieldset.disabled = !current || operation !== null;
        save.disabled = fieldset.disabled || !dirty;
        reload.disabled = operation !== null;
    }

    function display(data) {
        current = data;
        dirty = false;
        fillServiceAddresses(data.adminAddress, data.apiAddress ?? "");
        input.adminPort.value = data.adminPort;
        input.apiPort.value = data.apiPort ?? "";
        input.loginPassword.value = "";
        input.newSecondaryPassword.value = "";
        admin.bindText(byId("service-active-admin"), endpoint(data.activeAdminAddress, data.activeAdminPort));
        admin.bindText(byId("service-saved-admin"), endpoint(data.adminAddress, data.adminPort));
        admin.bindText(byId("service-active-api"), data.activeApiPort
            ? endpoint(data.activeApiAddress, data.activeApiPort) : [data.apiStartupIssue ? "liveListenFailed" : "serviceApiNotListening"]);
        admin.bindText(byId("service-saved-api"), data.apiAddress && data.apiPort
            ? endpoint(data.apiAddress, data.apiPort) : ["serviceApiNotConfigured"]);
        byId("service-password-pending").hidden = !data.passwordRestartPending;
    }

    async function run(task) {
        if (operation !== null) return;
        const id = operation = Symbol();
        updateControls();
        message(null);
        try {
            const response = await task();
            if (operation !== id || !response) return;
            display(response.data);
            if (response.saved) message(["serviceSavedMessage"]);
        } catch (error) {
            if (operation === id) message(admin.errorDescription(error), true);
        } finally {
            if (operation === id) {
                operation = null;
                updateControls();
            }
        }
    }

    const load = () => run(async () => ({ data: await admin.loadServiceSettings() }));
    fillServiceAddresses();
    document.addEventListener("portmap:listen-addresses-changed", () => fillServiceAddresses());
    document.addEventListener("portmap:service-settings-open", () => { if (!dirty) void load(); });
    document.addEventListener("portmap:session-ended", () => {
        operation = null;
        current = null;
        dirty = false;
        form.reset();
        fillServiceAddresses("", "");
        byId("service-password-pending").hidden = true;
        for (const id of ["service-active-admin", "service-saved-admin", "service-active-api", "service-saved-api"])
            admin.bindText(byId(id), "—");
        message(null);
        updateControls();
    });
    reload.addEventListener("click", load);
    form.addEventListener("input", () => {
        dirty = true;
        updateControls();
    });
    form.addEventListener("submit", (event) => {
        event.preventDefault();
        if (!current || !dirty || operation !== null) return;
        const adminAddress = input.adminAddress.value.trim();
        const apiAddress = input.apiAddress.value.trim();
        const hasApiPort = input.apiPort.value !== "";
        if (!adminAddress) {
            message(["errorServiceAddress"], true);
            return;
        }
        if (!input.adminPort.validity.valid || !input.apiPort.validity.valid) {
            message(["errorServicePort"], true);
            return;
        }
        if (Boolean(apiAddress) !== hasApiPort) {
            message(["serviceApiPair"], true);
            (hasApiPort ? input.apiAddress : input.apiPort).focus();
            return;
        }

        const body = {
            revision: current.revision,
            adminAddress,
            adminPort: input.adminPort.valueAsNumber,
            apiAddress: apiAddress || null,
            apiPort: hasApiPort ? input.apiPort.valueAsNumber : null,
            loginPassword: input.loginPassword.value || null,
            newSecondaryPassword: input.newSecondaryPassword.value || null
        };
        void run(async () => {
            const data = await admin.saveServiceSettings(body);
            return data ? { data, saved: true } : null;
        });
    });
})();
