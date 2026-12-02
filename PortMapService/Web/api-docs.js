(() => {
    const locales = ["en", "fr", "ja", "ko", "zh-CN", "zh-TW", "it", "es"];
    const labels = {
        serviceLookupGuide: ["API usage", "Utiliser l’API", "API の呼び出し方法", "API 호출 방법", "API 调用说明", "API 呼叫說明", "Come chiamare l’API", "Cómo llamar a la API"],
        serviceLookupListener: [
            "Send an HTTP GET to the active API access endpoint. The lookup shares its address and port with the management API and requires no authentication. Restrict access to clients on trusted networks.",
            "Envoyez une requête HTTP GET au point d’accès actif de l’API. La recherche partage son adresse et son port avec l’API d’administration et ne nécessite aucune authentification. Limitez l’accès aux clients sur des réseaux de confiance.",
            "現在有効な API アクセスエンドポイントに HTTP GET を送信します。照会は管理 API と同じアドレスとポートで提供され、認証は不要です。信頼できるネットワーク上のクライアントだけにアクセスを許可してください。",
            "현재 활성 API 접속 엔드포인트로 HTTP GET을 보내세요. 조회는 관리 API와 주소 및 포트를 공유하며 인증이 필요하지 않습니다. 신뢰할 수 있는 네트워크의 클라이언트로 접근을 제한하세요.",
            "向当前生效的 API 访问接口 发起 HTTP GET。查询与管理 API 共用此地址和端口，查询无需鉴权。请将访问范围限制在可信网络内。",
            "向目前生效的 API 存取介面 發送 HTTP GET。查詢與管理 API 共用此位址和連接埠，查詢無需驗證。請限制只有受信任網路內的用戶端可以存取。",
            "Invia una richiesta HTTP GET all’endpoint attivo di accesso all’API. La ricerca condivide indirizzo e porta con l’API di amministrazione e non richiede autenticazione. Limita l’accesso ai client su reti fidate.",
            "Envía una solicitud HTTP GET al punto de acceso activo de la API. La consulta comparte dirección y puerto con la API de administración y no requiere autenticación. Limita el acceso a los clientes de redes de confianza."
        ],
        serviceLookupParameters: [
            "Read RemoteEndPoint from the forwarded TCP socket accepted by the backend. Pass its address as ip and its port as port. IPv4 and IPv6 are supported, and port must be 1–65535. URL-encode the query values.",
            "Relevez le RemoteEndPoint du socket TCP transféré que reçoit le service. Passez son adresse dans ip et son port dans port. IPv4 et IPv6 sont acceptés et le port doit être compris entre 1 et 65535. Encodez les valeurs des paramètres dans l’URL.",
            "バックエンドが受け付けた転送 TCP ソケットの RemoteEndPoint を読み取り、そのアドレスを ip、ポートを port に指定します。IPv4 と IPv6 に対応し、ポートは 1～65535 です。クエリパラメーターの値は URL エンコードしてください。",
            "백엔드가 수락한 전달 TCP 소켓의 RemoteEndPoint에서 주소와 포트를 읽어 ip와 port로 전달하세요. IPv4와 IPv6를 지원하며 포트 범위는 1–65535입니다. 쿼리 값은 URL 인코딩하세요.",
            "读取后端收到的转发 TCP 套接字的 RemoteEndPoint，把它的地址填入 ip、端口填入 port。支持 IPv4 和 IPv6，端口范围为 1–65535。对查询参数的值进行 URL 编码。",
            "讀取後端接收到的轉送 TCP 通訊端的 RemoteEndPoint，將其位址填入 ip、連接埠填入 port。支援 IPv4 和 IPv6，連接埠範圍為 1–65535。請對查詢參數值進行 URL 編碼。",
            "Leggi il RemoteEndPoint del socket TCP inoltrato accettato dal backend. Passa il suo indirizzo in ip e la sua porta in port. Sono supportati IPv4 e IPv6. La porta deve essere compresa tra 1 e 65535. Applica la codifica URL ai valori dei parametri.",
            "Lee RemoteEndPoint del socket TCP reenviado que acepta el backend. Pasa su dirección en ip y su puerto en port. Se admiten IPv4 e IPv6 y el puerto debe estar entre 1 y 65535. Codifica los valores de los parámetros para la URL."
        ],
        serviceLookupExample: ["Example HTTP request", "Exemple de requête HTTP", "HTTP リクエストの例", "HTTP 요청 예시", "HTTP 请求示例", "HTTP 請求範例", "Richiesta HTTP di esempio", "Ejemplo de solicitud HTTP"],
        serviceLookupReplaceHost: [
            "Replace the example host and port with those of your active API access endpoint. For a wildcard bind, use a reachable IP of the service host. Put brackets around IPv6 host addresses in the URL.",
            "Remplacez l’hôte et le port de l’exemple par ceux de votre écoute active. Pour une écoute sur toutes les interfaces, utilisez une adresse IP joignable du serveur. Placez les adresses IPv6 de l’hôte entre crochets dans l’URL.",
            "例のホストとポートを現在有効な API アクセスエンドポイントのものに置き換えます。全インターフェースで待ち受ける場合は、到達可能なサーバーの IP アドレスを使います。URL の IPv6 ホストは角括弧で囲みます。",
            "예시의 호스트와 포트를 현재 활성 API 접속 엔드포인트의 주소와 포트로 바꾸세요. 모든 인터페이스에서 수신하는 경우 서버의 접속 가능한 IP를 쓰세요. URL의 IPv6 호스트는 대괄호로 감싸세요.",
            "把示例主机和端口替换为当前生效的 API 访问接口 的地址和端口。如果绑定的是通配地址，请使用服务所在主机可达的具体 IP。URL 中的 IPv6 主机地址用方括号括起。",
            "將範例主機和連接埠換成目前生效的 API 存取介面 的位址和連接埠。如果綁定的是萬用位址，請使用服務主機可連線的具體 IP。URL 中的 IPv6 主機位址請加方括號。",
            "Sostituisci host e porta dell’esempio con quelli dell’endpoint attivo di accesso all’API. Con un indirizzo jolly, usa un IP raggiungibile dell’host del servizio. Nell’URL, racchiudi l’indirizzo IPv6 dell’host tra parentesi quadre.",
            "Sustituye el host y el puerto del ejemplo por los de la escucha activa. Si se escucha en todas las interfaces, usa una IP accesible del servidor. Encierra las direcciones IPv6 del host entre corchetes en la URL."
        ],
        serviceLookupFound: [
            "HTTP 200 when found. The response’s ip and port are the original client’s IP address and source port.",
            "HTTP 200 en cas de correspondance. Les champs ip et port de la réponse indiquent l’adresse IP et le port source du client d’origine.",
            "見つかった場合は HTTP 200 です。応答の ip と port は元のクライアントの IP アドレスと送信元ポートです。",
            "조회에 성공하면 HTTP 200을 반환합니다. 응답의 ip와 port는 원래 클라이언트의 IP 주소와 출발지 포트입니다.",
            "命中时返回 HTTP 200。响应中的 ip 和 port 是原客户端的 IP 地址和源端口。",
            "找到時回傳 HTTP 200。回應中的 ip 和 port 是原始用戶端的 IP 位址和來源連接埠。",
            "HTTP 200 se viene trovata una corrispondenza. I campi ip e port della risposta sono l’indirizzo IP e la porta di origine del client originale.",
            "HTTP 200 si hay coincidencia. Los campos ip y port de la respuesta son la dirección IP y el puerto de origen del cliente original."
        ],
        serviceLookupNotFound: ["HTTP 200 when no match is found", "HTTP 200 sans correspondance", "見つからなかった場合も HTTP 200", "일치하는 항목이 없으면 HTTP 200", "未命中时返回 HTTP 200", "找不到時回傳 HTTP 200", "HTTP 200 senza corrispondenza", "HTTP 200 si no hay coincidencia"],
        serviceLookupInvalid: ["Invalid or missing query parameters return HTTP 400.", "Des paramètres absents ou invalides renvoient HTTP 400.", "クエリパラメーターが不足しているか無効な場合は HTTP 400 です。", "쿼리 파라미터가 없거나 잘못되면 HTTP 400을 반환합니다.", "查询参数缺失或无效时返回 HTTP 400。", "查詢參數缺少或無效時回傳 HTTP 400。", "Parametri mancanti o non validi restituiscono HTTP 400.", "Si faltan parámetros o no son válidos, se devuelve HTTP 400."],
        docsLookupGroup: ["Backend lookup", "Recherche pour les services backend", "バックエンド照会", "백엔드 조회", "业务查询", "業務查詢", "Ricerca per il backend", "Consulta para el backend"],
        docsAutomationGroup: ["API key automation", "Automatisation par clé API", "API キーによる自動管理", "API 키 자동화", "API Key 自动化管理", "API Key 自動化管理", "Automazione con chiave API", "Automatización con clave API"],
        docsSessionGroup: ["Admin sessions and settings", "Sessions et paramètres d’administration", "管理セッションと設定", "관리 세션 및 설정", "后台会话与配置", "後台工作階段與設定", "Sessioni e impostazioni di amministrazione", "Sesiones y ajustes de administración"],
        docsKeysGroup: ["API key lifecycle", "Cycle de vie des clés API", "API キーの発行と失効", "API 키 수명 주기", "API Key 生命周期", "API Key 生命週期", "Ciclo di vita delle chiavi API", "Ciclo de vida de las claves API"],
        docsResponse: ["Example response", "Exemple de réponse", "レスポンスの例", "응답 예시", "响应示例", "回應範例", "Esempio di risposta", "Ejemplo de respuesta"],
        docsNoContent: ["No response body.", "Aucun corps de réponse.", "レスポンス本文はありません。", "응답 본문이 없습니다.", "无响应正文。", "無回應本文。", "Nessun corpo della risposta.", "Sin cuerpo de respuesta."],
        docsLookupSmtp: [
            "For SMTP, read RemoteEndPoint from the TCP socket accepted by the mail server and query while the connection is open. The record lasts for five minutes after both sides close and is cleared when PortMapService restarts.",
            "Pour SMTP, lisez RemoteEndPoint sur le socket TCP accepté par le serveur de messagerie et faites la recherche pendant la connexion. L’entrée est conservée cinq minutes après la fermeture des deux côtés et disparaît au redémarrage de PortMapService.",
            "SMTP では、メールサーバーが受け付けた TCP ソケットの RemoteEndPoint を使い、接続中に照会します。両側の接続が閉じてから 5 分間保持され、PortMapService の再起動時に消去されます。",
            "SMTP에서는 메일 서버가 수락한 TCP 소켓의 RemoteEndPoint를 읽어 접속 중에 조회하세요. 기록은 양쪽 연결이 닫힌 후 5분간 유지되며 PortMapService를 다시 시작하면 지워집니다.",
            "以 SMTP 为例，从邮件服务器接受的 TCP 套接字读取 RemoteEndPoint，并在连接存续期间查询。双向连接结束后记录保留 5 分钟，重启 PortMapService 会清空记录。",
            "以 SMTP 為例，從郵件伺服器接受的 TCP 通訊端讀取 RemoteEndPoint，並在連線期間查詢。雙向連線結束後保留記錄 5 分鐘，重新啟動 PortMapService 會清除記錄。",
            "Per SMTP, leggi RemoteEndPoint dal socket TCP accettato dal server di posta ed esegui la ricerca durante la connessione. Il record resta disponibile per cinque minuti dopo la chiusura di entrambi i lati e viene cancellato al riavvio di PortMapService.",
            "Para SMTP, lee RemoteEndPoint del socket TCP aceptado por el servidor de correo y consulta mientras la conexión siga abierta. El registro se conserva cinco minutos tras cerrarse ambos extremos y se elimina al reiniciar PortMapService."
        ],
        docsKeyAuth: [
            "The management API is available when the API access endpoint is active. Send each request to that address and port with X-API-Key. A missing, invalid or revoked key returns HTTP 401.",
            "L’API d’administration est disponible lorsque le point d’accès à l’API est actif. Envoyez chaque requête à cette adresse et à ce port avec X-API-Key. Une clé absente, invalide ou révoquée renvoie HTTP 401.",
            "管理 API は API アクセスエンドポイントが有効なときに使用できます。そのアドレスとポートに、X-API-Key を付けて各リクエストを送信します。キーがない、無効、または失効済みの場合は HTTP 401 です。",
            "관리 API는 API 접속 엔드포인트가 활성화되면 사용할 수 있습니다. 해당 주소와 포트로 요청을 보내고 매번 X-API-Key를 넣으세요. 키가 없거나 유효하지 않거나 폐기되었으면 HTTP 401을 반환합니다.",
            "API 访问接口 启用后，管理 API 才可调用。请使用此接口当前生效的地址和端口，每次请求携带 X-API-Key。密钥缺失、无效或已撤销时返回 HTTP 401。",
            "API 存取介面 啟用後，才可呼叫管理 API。請使用此介面目前生效的位址和連接埠，每次請求帶上 X-API-Key。金鑰缺少、無效或已撤銷時回傳 HTTP 401。",
            "L’API di amministrazione è disponibile quando l’endpoint di accesso all’API è attivo. Invia ogni richiesta a quell’indirizzo e porta con X-API-Key. Una chiave mancante, non valida o revocata restituisce HTTP 401.",
            "La API de administración está disponible cuando su punto de acceso está activo. Envía cada solicitud a esa dirección y puerto con X-API-Key. Una clave ausente, inválida o revocada devuelve HTTP 401."
        ],
        docsSessionAuth: [
            "Use the admin listener. Send Authorization: Bearer with the token returned by POST /api/login on each authenticated request. A missing or invalid session returns HTTP 401.",
            "Utilisez l’écoute d’administration. Joignez le jeton renvoyé par POST /api/login à Authorization: Bearer pour chaque requête authentifiée. Une session absente ou invalide renvoie HTTP 401.",
            "管理用の待ち受け先を使用します。認証が必要なリクエストでは、POST /api/login の token を Authorization: Bearer で送信します。セッションがないか無効な場合は HTTP 401 です。",
            "관리 수신 주소를 사용하세요. 인증이 필요한 요청에서 POST /api/login이 반환한 token을 Authorization: Bearer로 전달하세요. 세션이 없거나 유효하지 않으면 HTTP 401을 반환합니다.",
            "使用服务管理监听地址和端口。需要鉴权的请求通过 Authorization: Bearer 传递 POST /api/login 返回的 token。会话缺失或无效时返回 HTTP 401。",
            "使用服務管理監聽位址和連接埠。需要驗證的請求透過 Authorization: Bearer 傳遞 POST /api/login 回傳的 token。工作階段缺少或無效時回傳 HTTP 401。",
            "Usa il listener di amministrazione. Per ogni richiesta autenticata, invia con Authorization: Bearer il token restituito da POST /api/login. Una sessione mancante o non valida restituisce HTTP 401.",
            "Usa la escucha de administración. En las solicitudes autenticadas, envía con Authorization: Bearer el token devuelto por POST /api/login. Una sesión ausente o inválida devuelve HTTP 401."
        ],
        docsJson: [
            "For requests with a body, send JSON with Content-Type: application/json. Invalid JSON returns HTTP 400 and an unsupported content type returns HTTP 415.",
            "Pour les requêtes avec un corps, envoyez du JSON avec Content-Type: application/json. Un JSON invalide renvoie HTTP 400 et un type non pris en charge renvoie HTTP 415.",
            "本文を送る場合は Content-Type: application/json を指定します。JSON が無効な場合は HTTP 400、未対応の形式は HTTP 415 です。",
            "본문이 있는 요청은 Content-Type: application/json으로 JSON을 보내세요. JSON이 잘못되면 HTTP 400, 지원하지 않는 콘텐츠 형식이면 HTTP 415를 반환합니다.",
            "有请求体时使用 JSON，并设置 Content-Type: application/json。无效 JSON 返回 HTTP 400，不支持的内容类型返回 HTTP 415。",
            "有請求本文時使用 JSON，並設定 Content-Type: application/json。無效 JSON 回傳 HTTP 400，不支援的內容類型回傳 HTTP 415。",
            "Per le richieste con un corpo, invia JSON con Content-Type: application/json. Il JSON non valido restituisce HTTP 400 e un tipo non supportato restituisce HTTP 415.",
            "En las solicitudes con cuerpo, envía JSON con Content-Type: application/json. Un JSON no válido devuelve HTTP 400 y un tipo no admitido devuelve HTTP 415."
        ],
        docsMappingRevision: [
            "For writes, use the latest mapping revision. If it is stale, HTTP 409 is returned. Read the current configuration and merge your changes before trying again.",
            "Pour écrire, utilisez la dernière révision des règles. Une révision périmée renvoie HTTP 409. Relisez la configuration et fusionnez vos modifications avant de réessayer.",
            "書き込みには最新の転送設定の revision を使います。古い場合は HTTP 409 です。設定を読み直し、変更を反映してから再送信します。",
            "쓰기에는 최신 매핑 설정의 revision을 사용하세요. 이전 값이면 HTTP 409를 반환합니다. 현재 설정을 읽고 변경을 병합한 후 다시 시도하세요.",
            "写入时使用当前映射配置的 revision。修订号过期会返回 HTTP 409。请重新读取当前配置，合并变更后再提交。",
            "寫入時使用目前對應設定的 revision。修訂編號過期時回傳 HTTP 409。請重新讀取目前設定，合併變更後再送出。",
            "Per la scrittura, usa l’ultima revisione delle regole. Una revisione obsoleta restituisce HTTP 409. Rileggi la configurazione e integra le modifiche prima di riprovare.",
            "Usa la revisión actual de las reglas para escribir. Una revisión obsoleta devuelve HTTP 409. Vuelve a leer la configuración y combina los cambios antes de intentarlo de nuevo."
        ],
        docsRuleQuery: [
            "Supply the URL-encoded ruleId. Invalid or missing parameters return HTTP 400 and an unknown rule returns HTTP 404.",
            "Fournissez ruleId encodé pour l’URL. Un paramètre manquant ou invalide renvoie HTTP 400 et une règle introuvable renvoie HTTP 404.",
            "URL エンコードした ruleId を指定します。必須パラメーターの欠落や不正な値は HTTP 400、ルールが見つからない場合は HTTP 404 です。",
            "URL 인코딩한 ruleId를 전달하세요. 매개 변수가 없거나 잘못되면 HTTP 400, 규칙이 없으면 HTTP 404를 반환합니다.",
            "传入经过 URL 编码的 ruleId。参数无效或缺失时返回 HTTP 400，规则不存在时返回 HTTP 404。",
            "傳入經過 URL 編碼的 ruleId。參數無效或缺少時回傳 HTTP 400，規則不存在時回傳 HTTP 404。",
            "Fornisci ruleId con la codifica URL. Parametri mancanti o non validi restituiscono HTTP 400 e una regola inesistente restituisce HTTP 404.",
            "Envía ruleId codificado para la URL. Los parámetros ausentes o inválidos devuelven HTTP 400 y una regla inexistente devuelve HTTP 404."
        ],
        docsReadRules: ["List saved forwarding rules and their current mapping revision.", "Liste les règles de transfert enregistrées et leur révision actuelle.", "保存済みの転送ルールと現在の設定リビジョンを取得します。", "저장된 전달 규칙과 현재 매핑 수정 번호를 조회합니다.", "读取已保存的转发规则及当前映射配置修订号。", "讀取已儲存的轉送規則及目前對應設定的修訂編號。", "Elenca le regole di inoltro salvate e la revisione attuale.", "Enumera las reglas de reenvío guardadas y su revisión actual."],
        docsAddRule: [
            "Supply at least listenPort, targetHost and targetPort in rule. The service generates id. Invalid rule data returns HTTP 400 and a listener conflict may return HTTP 409.",
            "Indiquez au minimum listenPort, targetHost et targetPort dans rule. Le service génère id. Une règle invalide renvoie HTTP 400 et un conflit d’écoute peut renvoyer HTTP 409.",
            "rule には少なくとも listenPort、targetHost、targetPort を指定します。id はサービスが生成します。ルールが無効な場合は HTTP 400、待ち受けの競合時は HTTP 409 が返ることがあります。",
            "rule에 최소한 listenPort, targetHost, targetPort를 넣으세요. id는 서비스가 생성합니다. 잘못된 규칙에는 HTTP 400, 수신 주소 충돌에는 HTTP 409가 반환될 수 있습니다.",
            "rule 至少填写 listenPort、targetHost 和 targetPort。id 由服务生成。规则无效时返回 HTTP 400，监听冲突时可能返回 HTTP 409。",
            "rule 至少填寫 listenPort、targetHost 和 targetPort。id 由服務產生。規則無效時回傳 HTTP 400，監聽衝突時可能回傳 HTTP 409。",
            "In rule indica almeno listenPort, targetHost e targetPort. Il servizio genera id. I dati non validi restituiscono HTTP 400 e un conflitto di ascolto può restituire HTTP 409.",
            "Incluye al menos listenPort, targetHost y targetPort en rule. El servicio genera id. Una regla no válida devuelve HTTP 400 y un conflicto de escucha puede devolver HTTP 409."
        ],
        docsRemoveRule: ["Delete a forwarding rule using ruleId and revision in the query.", "Supprime une règle de transfert avec ruleId et revision dans la requête.", "クエリの ruleId と revision を使って転送ルールを削除します。", "쿼리의 ruleId와 revision을 사용해 전달 규칙을 삭제합니다.", "通过查询参数 ruleId 和 revision 删除转发规则。", "透過查詢參數 ruleId 和 revision 刪除轉送規則。", "Elimina una regola di inoltro usando ruleId e revision nella query.", "Elimina una regla de reenvío con ruleId y revision en la consulta."],
        docsReadList: ["Read the selected access list and mapping revision.", "Lit la liste d’accès choisie et la révision des règles.", "指定したアクセスリストと転送設定のリビジョンを取得します。", "선택한 접근 목록과 매핑 수정 번호를 읽습니다.", "读取指定访问名单及当前映射配置修订号。", "讀取指定存取清單及目前對應設定的修訂編號。", "Legge l’elenco di accesso scelto e la revisione delle regole.", "Lee la lista de acceso seleccionada y la revisión de las reglas."],
        docsReplaceList: [
            "Replace the entire selected list. entries accepts single IPs, CIDR blocks and inclusive IP ranges. Send entries as [] to clear it. Invalid entries or a missing array return HTTP 400.",
            "Remplace la liste choisie en entier. entries accepte les IP, les blocs CIDR et les plages inclusives. Envoyez [] dans entries pour la vider. Une entrée invalide ou un tableau manquant renvoie HTTP 400.",
            "指定したリスト全体を置き換えます。entries には単一 IP、CIDR、両端を含む IP 範囲を指定できます。空にする場合は entries に [] を指定します。値が無効か配列がない場合は HTTP 400 です。",
            "선택한 목록 전체를 바꿉니다. entries에는 단일 IP, CIDR, 양 끝을 포함하는 IP 범위를 넣을 수 있습니다. 지우려면 entries에 []를 보내세요. 항목이 잘못되었거나 배열이 없으면 HTTP 400을 반환합니다.",
            "整份替换指定名单。entries 支持单个 IP、CIDR 和含首尾的 IP 区间。传入 [] 可清空名单。名单条目无效或缺少数组时返回 HTTP 400。",
            "整份取代指定清單。entries 支援單一 IP、CIDR 和包含頭尾的 IP 範圍。傳入 [] 可清空清單。項目無效或缺少陣列時回傳 HTTP 400。",
            "Sostituisce l’intero elenco scelto. entries accetta IP singoli, blocchi CIDR e intervalli inclusivi. Invia [] in entries per svuotarlo. Voci non valide o un array mancante restituiscono HTTP 400.",
            "Sustituye toda la lista seleccionada. entries admite IP individuales, bloques CIDR e intervalos inclusivos. Envía [] en entries para vaciarla. Las entradas inválidas o una matriz ausente devuelven HTTP 400."
        ],
        docsLogin: [
            "Send the login password in password to obtain a session token. This call requires no Bearer header. HTTP 401 indicates an incorrect password and HTTP 429 indicates a temporary login limit.",
            "Envoyez le mot de passe de connexion dans password pour obtenir un jeton de session. Cet appel ne nécessite pas d’en-tête Bearer. HTTP 401 signale un mot de passe incorrect et HTTP 429 une limite de connexion temporaire.",
            "password にログインパスワードを指定してセッショントークンを取得します。この呼び出しに Bearer は不要です。パスワードが違う場合は HTTP 401、一時的にログインが制限されている場合は HTTP 429 です。",
            "password에 로그인 비밀번호를 보내 세션 토큰을 받습니다. 이 요청에는 Bearer 헤더가 필요 없습니다. 비밀번호가 틀리면 HTTP 401, 로그인이 일시 제한되면 HTTP 429를 반환합니다.",
            "通过 password 提交登录密码以获取会话 token。此接口无需 Bearer 请求头。密码错误返回 HTTP 401，登录暂时受限返回 HTTP 429。",
            "透過 password 提交登入密碼以取得工作階段 token。此介面無需 Bearer 請求標頭。密碼錯誤回傳 HTTP 401，登入暫時受限回傳 HTTP 429。",
            "Invia la password di accesso in password per ottenere un token di sessione. Questa chiamata non richiede l’intestazione Bearer. HTTP 401 indica una password errata e HTTP 429 un limite temporaneo di accesso.",
            "Envía la contraseña de inicio de sesión en password para obtener un token de sesión. Esta llamada no requiere la cabecera Bearer. HTTP 401 indica una contraseña incorrecta y HTTP 429 un límite temporal de inicio de sesión."
        ],
        docsLogout: ["End the session identified by the Bearer token.", "Termine la session identifiée par le jeton Bearer.", "Bearer トークンに対応するセッションを終了します。", "Bearer 토큰에 해당하는 세션을 종료합니다.", "使当前 Bearer token 对应的会话失效。", "使目前 Bearer token 對應的工作階段失效。", "Termina la sessione identificata dal token Bearer.", "Cierra la sesión identificada por el token Bearer."],
        docsState: ["Read the mapping settings, per-rule status, visitor IP and local listen addresses.", "Lit les paramètres de transfert, l’état de chaque règle, l’IP du visiteur et les adresses d’écoute locales.", "転送設定、各ルールの状態、アクセス元 IP、ローカル待ち受けアドレスを取得します。", "매핑 설정, 규칙별 상태, 방문자 IP와 로컬 수신 주소를 조회합니다.", "读取映射配置、各规则状态、访问者 IP 和本机监听地址。", "讀取對應設定、各規則狀態、訪客 IP 和本機監聽位址。", "Legge le impostazioni di inoltro, lo stato delle regole, l’IP del visitatore e gli indirizzi di ascolto locali.", "Lee los ajustes de reenvío, el estado de cada regla, la IP del visitante y las direcciones de escucha locales."],
        docsTraffic: [
            "Read the timestamped traffic snapshot. Each rule reports cumulative sent bytes and active connections. resources contains process metrics.",
            "Lit un relevé horodaté du trafic. Chaque règle indique les octets envoyés cumulés et les connexions actives. resources contient les mesures du processus.",
            "時刻付きの通信量スナップショットを取得します。各ルールは送信バイトの累計とアクティブ接続数を返します。resources にはプロセスの指標が入ります。",
            "시각이 표시된 트래픽 스냅샷을 읽습니다. 규칙별 누적 전송 바이트와 활성 연결 수를 반환하며 resources에는 프로세스 지표가 포함됩니다.",
            "读取带采样时间的流量快照。各规则返回累计传输字节数和活动连接数，resources 包含进程指标。",
            "讀取附取樣時間的流量快照。各規則回傳累計傳輸位元組數與作用中連線數，resources 包含程序指標。",
            "Legge un’istantanea del traffico con data e ora. Ogni regola riporta i byte inviati cumulativi e le connessioni attive. resources contiene le metriche del processo.",
            "Lee una instantánea del tráfico con su marca de tiempo. Cada regla incluye los bytes enviados acumulados y las conexiones activas. resources contiene las métricas del proceso."
        ],
        docsConnections: ["Read the original client endpoints of a rule’s active TCP connections.", "Lit les adresses et ports des clients d’origine des connexions TCP actives d’une règle.", "指定ルールのアクティブな TCP 接続について、元のクライアントのエンドポイントを取得します。", "규칙의 활성 TCP 연결에서 원래 클라이언트의 주소와 포트를 읽습니다.", "读取指定规则的活动 TCP 连接及其原始客户端 IP 和源端口。", "讀取指定規則的作用中 TCP 連線及原始用戶端 IP 和來源連接埠。", "Legge gli endpoint dei client originali delle connessioni TCP attive di una regola.", "Lee las direcciones y puertos de los clientes originales de las conexiones TCP activas de una regla."],
        docsProbe: [
            "Probe saved TCP targets in batches. Start with offset 0 and the current revision. Use each returned nextOffset until it is null. An invalid offset returns HTTP 400, a changed revision returns HTTP 409 and a busy probe returns HTTP 429.",
            "Teste par lots les cibles TCP enregistrées. Commencez à offset 0 avec la révision courante. Utilisez chaque nextOffset jusqu’à ce qu’il vaille null. Un décalage invalide renvoie HTTP 400, une révision modifiée HTTP 409 et un test déjà en cours HTTP 429.",
            "保存済みの TCP 転送先をまとめて確認します。現在の revision と offset 0 で開始し、nextOffset が null になるまで続けます。無効な offset は HTTP 400、revision の変更は HTTP 409、確認処理が実行中の場合は HTTP 429 です。",
            "저장된 TCP 대상을 일괄 검사합니다. 현재 revision과 offset 0으로 시작하고 nextOffset이 null이 될 때까지 이어서 요청하세요. offset이 잘못되면 HTTP 400, revision이 바뀌면 HTTP 409, 검사가 진행 중이면 HTTP 429를 반환합니다.",
            "分批检测已保存的 TCP 目标。使用当前 revision，从 offset 0 开始，按响应中的 nextOffset 继续，直到返回 null。偏移无效返回 HTTP 400，修订号不匹配返回 HTTP 409，已有检测在运行时返回 HTTP 429。",
            "分批檢查已儲存的 TCP 目標。使用目前 revision，從 offset 0 開始，按回應中的 nextOffset 繼續，直到回傳 null。位移無效時回傳 HTTP 400，修訂編號不符時回傳 HTTP 409，已有檢查執行時回傳 HTTP 429。",
            "Verifica a gruppi le destinazioni TCP salvate. Parti da offset 0 e dalla revisione corrente. Prosegui con nextOffset finché è null. Un offset non valido restituisce HTTP 400, una revisione cambiata HTTP 409 e una verifica in corso HTTP 429.",
            "Comprueba por lotes los destinos TCP guardados. Empieza con offset 0 y la revisión actual. Usa cada nextOffset hasta que sea null. Un desplazamiento inválido devuelve HTTP 400, una revisión cambiada HTTP 409 y una comprobación ya en curso HTTP 429."
        ],
        docsSecondary: [
            "This operation also requires the current secondary password in secondaryPassword. An invalid or temporarily blocked password returns HTTP 403.",
            "Cette opération nécessite aussi le mot de passe secondaire actuel dans secondaryPassword. Un mot de passe invalide ou temporairement bloqué renvoie HTTP 403.",
            "この操作では現在の二次パスワードを secondaryPassword に指定します。パスワードが無効、または一時的にロックされている場合は HTTP 403 です。",
            "이 작업에는 secondaryPassword로 현재 2차 비밀번호도 보내야 합니다. 비밀번호가 유효하지 않거나 일시 차단되었으면 HTTP 403을 반환합니다.",
            "此操作还需通过 secondaryPassword 提交当前二级密码。密码无效或因尝试次数过多暂时锁定时返回 HTTP 403。",
            "此操作還需透過 secondaryPassword 提交目前的二級密碼。密碼無效或因嘗試次數過多暫時鎖定時回傳 HTTP 403。",
            "Questa operazione richiede anche la password secondaria attuale in secondaryPassword. Una password non valida o bloccata temporaneamente restituisce HTTP 403.",
            "Esta operación también requiere la contraseña secundaria actual en secondaryPassword. Una contraseña inválida o bloqueada temporalmente devuelve HTTP 403."
        ],
        docsSaveSettings: [
            "Submit the full settings object from GET /api/state with the intended edits and current revision. The response has the same shape as GET /api/state. Invalid settings return HTTP 400 and revision or listener conflicts return HTTP 409.",
            "Envoyez l’objet settings complet de GET /api/state avec vos modifications et la révision actuelle. La réponse reprend le format de GET /api/state. Des paramètres invalides renvoient HTTP 400, un conflit de révision ou d’écoute HTTP 409.",
            "GET /api/state の settings 全体に変更を反映し、現在の revision とともに送信します。応答は GET /api/state と同じ形式です。無効な設定は HTTP 400、revision や待ち受けの競合は HTTP 409 です。",
            "GET /api/state에서 받은 settings 전체에 변경을 반영한 뒤 현재 revision으로 보내세요. 응답 구조는 GET /api/state와 같습니다. 설정이 잘못되면 HTTP 400, 수정 번호나 수신 주소가 충돌하면 HTTP 409를 반환합니다.",
            "从 GET /api/state 读取完整 settings，修改所需字段并提交当前 revision。成功响应与 GET /api/state 同形。配置无效返回 HTTP 400，修订号或监听冲突返回 HTTP 409。",
            "從 GET /api/state 讀取完整 settings，修改所需欄位並提交目前的 revision。成功回應與 GET /api/state 格式相同。設定無效時回傳 HTTP 400，修訂編號或監聽衝突時回傳 HTTP 409。",
            "Invia l’oggetto settings completo di GET /api/state con le modifiche e la revisione attuale. La risposta ha lo stesso formato di GET /api/state. Impostazioni non valide restituiscono HTTP 400 e i conflitti di revisione o ascolto HTTP 409.",
            "Envía el objeto settings completo de GET /api/state con los cambios y la revisión actual. La respuesta tiene el mismo formato que GET /api/state. Los ajustes inválidos devuelven HTTP 400 y los conflictos de revisión o escucha HTTP 409."
        ],
        docsReadService: [
            "Read the currently active and saved listener addresses, the service settings revision and whether new passwords are pending a restart.",
            "Lit les adresses d’écoute actives et enregistrées, la révision des paramètres du service et si de nouveaux mots de passe attendent un redémarrage.",
            "現在有効な待ち受け先と保存済みの待ち受け先、サービス設定の revision、および新しいパスワードが再起動待ちかを取得します。",
            "현재 활성 및 저장된 수신 주소, 서비스 설정 수정 번호, 새 비밀번호의 재시작 대기 여부를 조회합니다.",
            "读取当前生效与已保存的监听地址、服务设置修订号和新密码是否等待重启生效。",
            "讀取目前生效與已儲存的監聽位址、服務設定修訂編號和新密碼是否等待重新啟動生效。",
            "Legge gli indirizzi di ascolto attivi e salvati, la revisione del servizio e se le nuove password sono in attesa del riavvio.",
            "Lee las direcciones de escucha activas y guardadas, la revisión de ajustes del servicio y si las nuevas contraseñas están pendientes de un reinicio."
        ],
        docsSaveService: [
            "Use revision from GET /api/service-settings. Set both apiAddress and apiPort to null to disable the shared API access endpoint. Omit the new password fields to keep the existing passwords. Saved changes take effect after restart. Invalid settings return HTTP 400 and conflicts return HTTP 409.",
            "Utilisez revision de GET /api/service-settings. Passez apiAddress et apiPort à null pour désactiver le point d’accès partagé à l’API. Omettez les champs de nouveaux mots de passe pour conserver les valeurs. Les changements prennent effet au redémarrage. Des paramètres invalides renvoient HTTP 400 et les conflits HTTP 409.",
            "GET /api/service-settings の revision を使います。共有 API アクセスエンドポイントを無効にするには apiAddress と apiPort を両方 null にします。パスワードを変更しない場合は新しい値を省略します。変更は再起動後に反映されます。無効な設定は HTTP 400、競合は HTTP 409 です。",
            "GET /api/service-settings의 revision을 사용하세요. 공용 API 접속 엔드포인트를 끄려면 apiAddress와 apiPort를 모두 null로 지정하세요. 기존 비밀번호를 유지하려면 새 비밀번호 필드를 생략하세요. 저장한 변경은 다시 시작한 후 적용됩니다. 잘못된 설정에는 HTTP 400, 충돌에는 HTTP 409를 반환합니다.",
            "使用 GET /api/service-settings 返回的 revision。apiAddress 和 apiPort 均传 null 可关闭共用的 API 访问接口。省略新密码字段可保留原密码。保存内容重启后生效。设置无效返回 HTTP 400，冲突返回 HTTP 409。",
            "使用 GET /api/service-settings 回傳的 revision。apiAddress 和 apiPort 均傳 null 可停用共用的 API 存取介面。省略新密碼欄位可保留原密碼。儲存後於重新啟動時生效。設定無效回傳 HTTP 400，衝突回傳 HTTP 409。",
            "Usa revision di GET /api/service-settings. Imposta apiAddress e apiPort a null per disabilitare l’endpoint condiviso di accesso all’API. Ometti i campi delle nuove password per mantenere quelle esistenti. Le modifiche si applicano al riavvio. Impostazioni non valide restituiscono HTTP 400 e i conflitti HTTP 409.",
            "Usa revision de GET /api/service-settings. Envía apiAddress y apiPort como null para desactivar el punto de acceso compartido a la API. Omite los campos de las contraseñas nuevas para conservar las actuales. Los cambios se aplican al reiniciar. Los ajustes inválidos devuelven HTTP 400 y los conflictos HTTP 409."
        ],
        docsListKeys: ["List key IDs, names and creation dates.", "Liste les identifiants, les noms et les dates de création des clés.", "キーの ID、名前、作成日時を一覧表示します。", "키의 ID, 이름, 생성 날짜를 나열합니다.", "列出密钥的 ID、名称和创建时间。", "列出金鑰的 ID、名稱和建立時間。", "Elenca gli ID, i nomi e le date di creazione delle chiavi.", "Enumera los ID, nombres y fechas de creación de las claves."],
        docsCreateKey: [
            "Create a named API key. The key field contains the secret and is returned only in this creation response. An invalid name returns HTTP 400.",
            "Crée une clé API nommée. Le champ key contient le secret et apparaît uniquement dans cette réponse de création. Un nom invalide renvoie HTTP 400.",
            "名前付きの API キーを作成します。秘密値を含む key は作成時の応答でのみ返されます。名前が無効な場合は HTTP 400 です。",
            "이름이 지정된 API 키를 만듭니다. 비밀 값을 담은 key는 생성 응답에서 한 번만 반환됩니다. 이름이 잘못된 경우 HTTP 400을 반환합니다.",
            "创建带名称的 API Key。明文密钥在 key 字段中，仅在本次创建响应返回。名称无效时返回 HTTP 400。",
            "建立具名的 API Key。明文金鑰位於 key 欄位，僅於本次建立回應中回傳。名稱無效時回傳 HTTP 400。",
            "Crea una chiave API con un nome. Il campo key contiene il segreto ed è restituito solo nella risposta di creazione. Un nome non valido restituisce HTTP 400.",
            "Crea una clave API con nombre. El campo key contiene el secreto y solo se devuelve en la respuesta de creación. Un nombre inválido devuelve HTTP 400."
        ],
        docsRevokeKey: [
            "Revoke the key identified by id in the path. Revocation takes effect immediately. An invalid ID returns HTTP 400 and an unknown ID returns HTTP 404.",
            "Révoque la clé identifiée par id dans le chemin. La révocation prend effet immédiatement. Un identifiant invalide renvoie HTTP 400 et un identifiant inconnu renvoie HTTP 404.",
            "パスの id で指定されたキーを失効させます。失効は直ちに反映されます。id の形式が無効な場合は HTTP 400、該当するキーがない場合は HTTP 404 です。",
            "경로의 id로 지정한 키를 폐기합니다. 즉시 적용되며 id가 잘못되면 HTTP 400, 해당 키가 없으면 HTTP 404를 반환합니다.",
            "按路径中的 id 撤销密钥，撤销立即生效。ID 格式无效返回 HTTP 400，密钥不存在返回 HTTP 404。",
            "按路徑中的 id 撤銷金鑰，撤銷立即生效。ID 格式無效回傳 HTTP 400，金鑰不存在時回傳 HTTP 404。",
            "Revoca la chiave identificata da id nel percorso. La revoca è immediata. Un ID non valido restituisce HTTP 400 e un ID sconosciuto restituisce HTTP 404.",
            "Revoca la clave indicada por id en la ruta. La revocación se aplica de inmediato. Un ID inválido devuelve HTTP 400 y un ID desconocido devuelve HTTP 404."
        ],
        docsKeyUnavailable: [
            "An unavailable key store returns HTTP 503. Create or revoke can return HTTP 409 if the change cannot be saved. Creation also returns HTTP 409 when the key limit is reached.",
            "Si le stockage des clés est indisponible, HTTP 503 est renvoyé. Une création ou une révocation non enregistrable peut renvoyer HTTP 409. La création renvoie aussi HTTP 409 si la limite de clés est atteinte.",
            "キーストアが利用できない場合は HTTP 503 です。作成や失効を保存できない場合は HTTP 409 が返ることがあります。キー数の上限に達した場合も作成は HTTP 409 です。",
            "키 저장소를 사용할 수 없으면 HTTP 503을 반환합니다. 생성 또는 폐기 내용을 저장할 수 없으면 HTTP 409가 반환될 수 있습니다. 최대 키 수에 도달해도 생성 요청에 HTTP 409를 반환합니다.",
            "密钥存储不可用时返回 HTTP 503。创建或撤销时若无法保存可能返回 HTTP 409。达到密钥数量上限时，创建也会返回 HTTP 409。",
            "金鑰儲存區無法使用時回傳 HTTP 503。建立或撤銷時若無法儲存可能回傳 HTTP 409。達到金鑰數量上限時，建立也會回傳 HTTP 409。",
            "Un archivio di chiavi non disponibile restituisce HTTP 503. Creazione e revoca possono restituire HTTP 409 se non è possibile salvare. La creazione restituisce HTTP 409 anche al raggiungimento del limite di chiavi.",
            "Un almacén de claves no disponible devuelve HTTP 503. Crear o revocar puede devolver HTTP 409 si no se puede guardar el cambio. La creación también devuelve HTTP 409 al alcanzar el límite de claves."
        ]
    };

    const fieldLabels = {
        fields: ["Field reference", "Description des champs", "フィールドの説明", "필드 설명", "字段说明", "欄位說明", "Descrizione dei campi", "Descripción de los campos"],
        headers: ["Request headers", "En-têtes de requête", "リクエストヘッダー", "요청 헤더", "请求头", "請求標頭", "Intestazioni della richiesta", "Cabeceras de solicitud"],
        query: ["Query parameters", "Paramètres de requête", "クエリパラメーター", "쿼리 매개변수", "查询参数", "查詢參數", "Parametri di query", "Parámetros de consulta"],
        path: ["Path parameters", "Paramètres de chemin", "パスパラメーター", "경로 매개변수", "路径参数", "路徑參數", "Parametri di percorso", "Parámetros de ruta"],
        request: ["Request JSON", "JSON de la requête", "リクエスト JSON", "요청 JSON", "请求 JSON", "請求 JSON", "JSON della richiesta", "JSON de solicitud"],
        response: ["Success response JSON", "JSON de réponse en cas de succès", "成功時のレスポンス JSON", "성공 응답 JSON", "成功响应 JSON", "成功回應 JSON", "JSON della risposta riuscita", "JSON de respuesta correcta"],
        errorResponse: ["Error response JSON", "JSON de réponse d’erreur", "エラーレスポンス JSON", "오류 응답 JSON", "错误响应 JSON", "錯誤回應 JSON", "JSON della risposta di errore", "JSON de respuesta de error"],
        errorIntro: ["When the service returns a JSON error, the body uses these fields.", "Lorsqu’une erreur est renvoyée en JSON, son corps utilise ces champs.", "サービスが JSON でエラーを返す場合、本文は次のフィールドを使用します。", "서비스가 JSON으로 오류를 반환할 때 본문에 이 필드를 사용합니다.", "服务返回 JSON 错误时，响应正文使用以下字段。", "服務回傳 JSON 錯誤時，回應本文使用以下欄位。", "Quando il servizio restituisce un errore in JSON, il corpo usa questi campi.", "Si el servicio devuelve un error en JSON, el cuerpo usa estos campos."],
        name: ["Field", "Champ", "フィールド", "필드", "字段", "欄位", "Campo", "Campo"],
        meaning: ["Meaning", "Signification", "意味", "의미", "含义", "含義", "Significato", "Significado"],
        required: ["Required", "Obligatoire", "必須", "필수", "必填", "必填", "Obbligatorio", "Obligatorio"],
        optional: ["Optional", "Facultatif", "任意", "선택", "可选", "選填", "Facoltativo", "Opcional"],
        apiKeyHeader: ["Secret returned at key creation.", "Secret renvoyé lors de la création de la clé.", "キー発行時に返される秘密値です。", "키 생성 시 반환된 비밀 값입니다.", "创建密钥时返回的明文密钥。", "建立金鑰時回傳的明文金鑰。", "Segreto restituito alla creazione della chiave.", "Secreto devuelto al crear la clave."],
        bearerHeader: ["Session token from login, prefixed with Bearer and a space.", "Jeton de connexion précédé de Bearer et d’une espace.", "Bearer と空白に続けてログイン時のトークンを指定します。", "Bearer와 공백 뒤에 로그인에서 받은 토큰을 넣습니다.", "登录返回的会话 token，前缀为 Bearer 加一个空格。", "登入回傳的工作階段 token，前綴為 Bearer 加一個空格。", "Token di accesso preceduto da Bearer e uno spazio.", "Token de inicio de sesión precedido de Bearer y un espacio."],
        contentType: ["Media type of the JSON body.", "Type de média du corps JSON.", "JSON 本文のメディアタイプです。", "JSON 본문의 미디어 유형입니다.", "JSON 请求正文的媒体类型。", "JSON 請求本文的媒體類型。", "Tipo di contenuto del corpo JSON.", "Tipo de contenido del cuerpo JSON."],
        mappingRevision: ["Mapping configuration revision. For a request, use the latest value read from the service.", "Révision de la configuration des règles. Pour une requête, utilisez la dernière valeur lue.", "転送設定のリビジョンです。リクエストにはサービスから取得した最新値を指定します。", "매핑 구성의 수정 번호입니다. 요청에는 서비스에서 읽은 최신 값을 사용합니다.", "映射配置修订号。请求中使用最近一次从服务读取的值。", "對應設定修訂編號。請求中使用最近一次從服務讀取的值。", "Revisione della configurazione delle regole. Per una richiesta, usa l’ultimo valore letto dal servizio.", "Revisión de la configuración de reenvío. En una solicitud, usa el último valor leído del servicio."],
        serviceRevision: ["Service settings revision. Use the value from GET /api/service-settings when saving.", "Révision des paramètres du service. Pour enregistrer, utilisez la valeur renvoyée par GET /api/service-settings.", "サービス設定のリビジョンです。保存時は GET /api/service-settings の値を指定します。", "서비스 설정 수정 번호입니다. 저장할 때 GET /api/service-settings의 값을 사용합니다.", "服务设置修订号。保存时使用 GET /api/service-settings 返回的值。", "服務設定修訂編號。儲存時使用 GET /api/service-settings 回傳的值。", "Revisione delle impostazioni del servizio. Per salvare, usa il valore di GET /api/service-settings.", "Revisión de los ajustes del servicio. Para guardar, usa el valor de GET /api/service-settings."],
        ruleReference: ["ID of an existing rule. URL-encode it in the query string.", "ID d’une règle existante. Encodez-le dans l’URL.", "既存ルールの ID です。クエリでは URL エンコードします。", "기존 규칙의 ID입니다. 쿼리 문자열에서 URL 인코딩합니다.", "已有规则的 ID，放入查询字符串时需进行 URL 编码。", "既有規則的 ID，放入查詢字串時需進行 URL 編碼。", "ID di una regola esistente. Codificalo per l’URL nella query.", "ID de una regla existente. Codifícalo para la URL en la consulta."],
        ruleId: ["Unique mapping rule ID.", "ID unique de la règle de transfert.", "転送ルール固有の ID です。", "매핑 규칙의 고유 ID입니다.", "映射规则的唯一 ID。", "對應規則的唯一 ID。", "ID univoco della regola di inoltro.", "ID único de la regla de reenvío."],
        ruleName: ["Display name of the rule. Defaults to an empty string.", "Nom affiché de la règle. Vide par défaut.", "ルールの表示名です。既定値は空文字列です。", "규칙의 표시 이름입니다. 기본값은 빈 문자열입니다.", "规则显示名称，默认空字符串。", "規則顯示名稱，預設空字串。", "Nome visualizzato della regola. Vuoto per impostazione predefinita.", "Nombre visible de la regla. Por defecto, es una cadena vacía."],
        ruleEnabled: ["Whether the rule listens for traffic. Defaults to true.", "Indique si la règle écoute le trafic. Vaut true par défaut.", "ルールの待ち受けを有効にするかどうかです。既定値は true です。", "규칙이 연결을 수신하는지 나타냅니다. 기본값은 true입니다.", "是否启用规则的转发监听，默认 true。", "是否啟用規則的轉送監聽，預設 true。", "Indica se la regola resta in ascolto. Valore predefinito true.", "Indica si la regla permanece a la escucha. Por defecto, true."],
        ruleListenAddress: ["Local IPv4 or IPv6 address that receives client connections. Defaults to 127.0.0.1.", "Adresse IPv4 ou IPv6 locale qui reçoit les connexions clientes. Par défaut, 127.0.0.1.", "クライアント接続を受けるローカル IPv4 または IPv6 アドレスです。既定値は 127.0.0.1 です。", "클라이언트 연결을 받는 로컬 IPv4 또는 IPv6 주소입니다. 기본값은 127.0.0.1입니다.", "接收客户端连接的本机 IPv4 或 IPv6 地址，默认 127.0.0.1。", "接收用戶端連線的本機 IPv4 或 IPv6 位址，預設 127.0.0.1。", "Indirizzo IPv4 o IPv6 locale che riceve le connessioni. Predefinito 127.0.0.1.", "Dirección IPv4 o IPv6 local que recibe conexiones. Por defecto, 127.0.0.1."],
        ruleListenPort: ["Local TCP port that receives client connections, 1–65535.", "Port TCP local qui reçoit les connexions clientes, de 1 à 65535.", "クライアント接続を受けるローカル TCP ポートです。範囲は 1～65535 です。", "클라이언트 연결을 받는 로컬 TCP 포트입니다. 범위는 1–65535입니다.", "接收客户端连接的本机 TCP 端口，范围为 1–65535。", "接收用戶端連線的本機 TCP 連接埠，範圍為 1–65535。", "Porta TCP locale che riceve le connessioni, da 1 a 65535.", "Puerto TCP local que recibe conexiones, de 1 a 65535."],
        ruleTargetHost: ["Backend IP address or DNS name that receives forwarded connections.", "Adresse IP ou nom DNS du service destinataire des connexions transférées.", "転送先バックエンドの IP アドレスまたは DNS 名です。", "전달된 연결을 받는 백엔드의 IP 주소 또는 DNS 이름입니다.", "接收转发连接的后端 IP 地址或 DNS 名称。", "接收轉送連線的後端 IP 位址或 DNS 名稱。", "Indirizzo IP o nome DNS del backend a cui inoltrare le connessioni.", "Dirección IP o nombre DNS del backend que recibe las conexiones reenviadas."],
        ruleTargetPort: ["TCP destination port on the backend, 1–65535.", "Port TCP de destination sur le service, de 1 à 65535.", "転送先バックエンドの TCP ポートです。範囲は 1～65535 です。", "백엔드의 대상 TCP 포트입니다. 범위는 1–65535입니다.", "后端目标 TCP 端口，范围为 1–65535。", "後端目標 TCP 連接埠，範圍為 1–65535。", "Porta TCP di destinazione sul backend, da 1 a 65535.", "Puerto TCP de destino en el backend, de 1 a 65535."],
        allow: ["Allowlist of client IPs, CIDR blocks or inclusive IP ranges. Defaults to [].", "Liste d’autorisation d’IP clientes, blocs CIDR ou plages inclusives. [] par défaut.", "クライアント IP、CIDR、両端を含む IP 範囲の許可リストです。既定値は [] です。", "클라이언트 IP, CIDR 또는 양 끝을 포함하는 IP 범위의 허용 목록입니다. 기본값은 []입니다.", "客户端白名单，接受 IP、CIDR 或含首尾的 IP 区间，默认 []。", "用戶端允許清單，接受 IP、CIDR 或含頭尾的 IP 範圍，預設 []。", "Elenco di IP client, blocchi CIDR o intervalli inclusivi consentiti. Predefinito [].", "Lista de IP de clientes, bloques CIDR o intervalos inclusivos permitidos. Por defecto, []."],
        deny: ["Denylist of client IPs, CIDR blocks or inclusive IP ranges. Defaults to [].", "Liste de blocage d’IP clientes, blocs CIDR ou plages inclusives. [] par défaut.", "クライアント IP、CIDR、両端を含む IP 範囲の拒否リストです。既定値は [] です。", "클라이언트 IP, CIDR 또는 양 끝을 포함하는 IP 범위의 차단 목록입니다. 기본값은 []입니다.", "客户端黑名单，接受 IP、CIDR 或含首尾的 IP 区间，默认 []。", "用戶端封鎖清單，接受 IP、CIDR 或含頭尾的 IP 範圍，預設 []。", "Elenco di IP client, blocchi CIDR o intervalli inclusivi bloccati. Predefinito [].", "Lista de IP de clientes, bloques CIDR o intervalos inclusivos bloqueados. Por defecto, []."],
        autoBanLimit: ["Connection threshold per source IP in a two-minute window. Defaults to 0, which disables automatic bans.", "Seuil de connexions par IP source sur deux minutes. Par défaut, 0 désactive le blocage automatique.", "送信元 IP ごとの 2 分間の接続数しきい値です。既定の 0 では自動遮断しません。", "출발지 IP별 2분간 연결 횟수 기준입니다. 기본값 0은 자동 차단을 끕니다.", "每个源 IP 两分钟内的连接次数阈值。默认 0，关闭自动封禁。", "每個來源 IP 兩分鐘內的連線次數門檻。預設 0，停用自動封鎖。", "Soglia di connessioni per IP sorgente in due minuti. Il valore predefinito 0 disattiva il blocco automatico.", "Umbral de conexiones por IP de origen en dos minutos. El valor 0 por defecto desactiva el bloqueo automático."],
        autoBanMinutes: ["Automatic ban duration in minutes, over 0 and at most 10080. Defaults to 30.", "Durée du blocage automatique en minutes, supérieure à 0 et au plus 10080. Par défaut, 30.", "自動遮断の時間（分）です。0 より大きく 10080 以下。既定値は 30 です。", "자동 차단 시간(분)입니다. 0 초과 10080 이하이며 기본값은 30입니다.", "自动封禁时长，单位为分钟，大于 0 且不超过 10080，默认 30。", "自動封鎖時長，單位為分鐘，大於 0 且不超過 10080，預設 30。", "Durata del blocco automatico in minuti. Maggiore di 0 e al massimo 10080. Predefinita 30.", "Duración del bloqueo automático en minutos, mayor que 0 y hasta 10080. Por defecto, 30."],
        maxConnections: ["Maximum concurrent connections for the rule, 1–4096. Defaults to 256.", "Connexions simultanées maximales de la règle, de 1 à 4096. Par défaut, 256.", "ルールの同時接続数の上限です。1～4096。既定値は 256 です。", "규칙의 최대 동시 연결 수입니다. 범위는 1–4096이며 기본값은 256입니다.", "规则允许的最大并发连接数，范围为 1–4096，默认 256。", "規則允許的最大並行連線數，範圍為 1–4096，預設 256。", "Connessioni simultanee massime della regola, da 1 a 4096. Predefinite 256.", "Máximo de conexiones simultáneas de la regla, de 1 a 4096. Por defecto, 256."],
        legacyXor: ["Whether to apply the legacy XOR transformation to forwarded data. Defaults to false.", "Indique si l’ancien traitement XOR est appliqué aux données transférées. Vaut false par défaut.", "転送データに旧形式の XOR 変換を適用するかどうかです。既定値は false です。", "전달 데이터에 구형 XOR 변환을 적용할지 나타냅니다. 기본값은 false입니다.", "是否对转发数据应用旧版 XOR 转换，默认 false。", "是否對轉送資料套用舊版 XOR 轉換，預設 false。", "Indica se applicare la trasformazione XOR precedente ai dati inoltrati. Predefinito false.", "Indica si se aplica la transformación XOR anterior a los datos reenviados. Por defecto, false."],
        rule: ["One forwarding rule.", "Une règle de transfert.", "1 件の転送ルールです。", "전달 규칙 하나입니다.", "一条转发规则。", "一條轉送規則。", "Una regola di inoltro.", "Una regla de reenvío."],
        rules: ["Saved forwarding rules.", "Règles de transfert enregistrées.", "保存済みの転送ルールです。", "저장된 전달 규칙입니다.", "已保存的转发规则。", "已儲存的轉送規則。", "Regole di inoltro salvate.", "Reglas de reenvío guardadas."],
        entries: ["Selected list of IPs, CIDR blocks or inclusive IP ranges. Send [] in PUT to clear it.", "Liste sélectionnée d’IP, de blocs CIDR ou de plages inclusives. Envoyez [] avec PUT pour la vider.", "指定した IP、CIDR、両端を含む IP 範囲のリストです。PUT で [] を送ると空になります。", "선택한 IP, CIDR 또는 양 끝을 포함하는 IP 범위 목록입니다. PUT으로 []를 보내면 비워집니다.", "指定名单中的 IP、CIDR 或含首尾的 IP 区间。PUT 传入 [] 可清空。", "指定清單中的 IP、CIDR 或包含頭尾的 IP 範圍。PUT 傳入 [] 可清空。", "Elenco scelto di IP, blocchi CIDR o intervalli inclusivi. Invia [] con PUT per svuotarlo.", "Lista seleccionada de IP, bloques CIDR o intervalos inclusivos. Envía [] con PUT para vaciarla."],
        settings: ["Mapping settings object.", "Objet des paramètres de transfert.", "転送設定オブジェクトです。", "매핑 설정 객체입니다.", "映射配置对象。", "對應設定物件。", "Oggetto delle impostazioni di inoltro.", "Objeto de ajustes de reenvío."],
        idleTimeout: ["Idle TCP connection timeout in seconds, 1–86400. Defaults to 1200.", "Délai d’inactivité TCP en secondes, de 1 à 86400. Par défaut, 1200.", "TCP 接続のアイドルタイムアウト（秒）です。1～86400。既定値は 1200 です。", "TCP 연결 유휴 제한 시간(초)입니다. 범위는 1–86400이며 기본값은 1200입니다.", "TCP 空闲连接超时时间，单位为秒，范围为 1–86400，默认 1200。", "TCP 閒置連線逾時時間，單位為秒，範圍為 1–86400，預設 1200。", "Timeout di inattività TCP in secondi, da 1 a 86400. Predefinito 1200.", "Tiempo de espera de inactividad de TCP en segundos, de 1 a 86400. Por defecto, 1200."],
        migratedApi: ["Stored fallback API endpoint, if present. The service manages this value.", "Point d’accès de secours enregistré, le cas échéant. Le service gère cette valeur.", "保存済みの予備 API エンドポイントです。値はサービスが管理します。", "저장된 대체 API 엔드포인트입니다. 이 값은 서비스가 관리합니다.", "已保存的备用 API 访问接口地址，由服务维护。", "已儲存的備用 API 存取介面位址，由服務維護。", "Endpoint API alternativo salvato, se presente. Il servizio gestisce questo valore.", "Punto de acceso alternativo guardado, si existe. El servicio gestiona este valor."],
        lookupIp: ["Peer IP from the backend socket’s RemoteEndPoint. This is the relay’s outgoing IP.", "IP distante du RemoteEndPoint du socket backend. C’est l’adresse de sortie du relais.", "バックエンドソケットの RemoteEndPoint にある接続元 IP です。中継の送信側 IP に当たります。", "백엔드 소켓 RemoteEndPoint의 상대 IP입니다. 릴레이의 발신 IP에 해당합니다.", "后端套接字 RemoteEndPoint 中的对端 IP，即转发服务连向后端所用的源 IP。", "後端通訊端 RemoteEndPoint 中的對端 IP，即轉送服務連向後端所用的來源 IP。", "IP remoto di RemoteEndPoint del socket del backend. È l’IP in uscita del relay.", "IP remota de RemoteEndPoint del socket del backend. Es la IP de salida del relé."],
        lookupPort: ["Peer port from the backend socket’s RemoteEndPoint, 1–65535. This is the relay’s outgoing source port.", "Port distant du RemoteEndPoint du socket backend, de 1 à 65535. C’est le port source du relais.", "バックエンドソケットの RemoteEndPoint にある接続元ポートです。中継の送信元ポートで、1～65535 です。", "백엔드 소켓 RemoteEndPoint의 상대 포트입니다. 릴레이의 출발지 포트이며 범위는 1–65535입니다.", "后端套接字 RemoteEndPoint 中的对端端口，即转发服务连向后端所用的源端口，范围为 1–65535。", "後端通訊端 RemoteEndPoint 中的對端連接埠，即轉送服務連向後端所用的來源連接埠，範圍為 1–65535。", "Porta remota di RemoteEndPoint del socket del backend, da 1 a 65535. È la porta di origine del relay.", "Puerto remoto de RemoteEndPoint del socket del backend, de 1 a 65535. Es el puerto de origen del relé."],
        found: ["true when the original client endpoint was resolved.", "true si le point d’origine du client a été trouvé.", "元のクライアントの接続元を特定できた場合は true です。", "원래 클라이언트의 접속 지점을 찾았으면 true입니다.", "找到原始客户端端点时为 true。", "找到原始用戶端端點時為 true。", "true se è stato individuato l’endpoint originale del client.", "true si se encontró el punto de origen del cliente."],
        clientIp: ["Original client IP address.", "Adresse IP du client d’origine.", "元のクライアントの IP アドレスです。", "원래 클라이언트의 IP 주소입니다.", "真实客户端的 IP 地址。", "原始用戶端的 IP 位址。", "Indirizzo IP del client originale.", "Dirección IP del cliente original."],
        clientPort: ["Original client’s TCP source port.", "Port TCP source du client d’origine.", "元のクライアントの TCP 送信元ポートです。", "원래 클라이언트의 TCP 출발지 포트입니다.", "真实客户端的 TCP 源端口。", "原始用戶端的 TCP 來源連接埠。", "Porta TCP di origine del client originale.", "Puerto TCP de origen del cliente original."],
        ipMiss: ["null when found is false.", "null si found vaut false.", "found が false の場合は null です。", "found가 false이면 null입니다.", "found 为 false 时返回 null。", "found 為 false 時回傳 null。", "null se found è false.", "null cuando found es false."],
        portMiss: ["0 when found is false.", "0 si found vaut false.", "found が false の場合は 0 です。", "found가 false이면 0입니다.", "found 为 false 时返回 0。", "found 為 false 時回傳 0。", "0 se found è false.", "0 cuando found es false."],
        loginPassword: ["Current admin login password.", "Mot de passe de connexion actuel.", "現在の管理用ログインパスワードです。", "현재 관리 로그인 비밀번호입니다.", "当前管理后台登录密码。", "目前管理後台登入密碼。", "Password attuale di accesso alla console.", "Contraseña actual de acceso a la consola."],
        loginToken: ["Session token to send in the Authorization header.", "Jeton de session à envoyer dans l’en-tête Authorization.", "Authorization ヘッダーで送信するセッショントークンです。", "Authorization 헤더에 넣을 세션 토큰입니다.", "后续放入 Authorization 请求头的会话 token。", "後續放入 Authorization 請求標頭的工作階段 token。", "Token di sessione da inviare nell’intestazione Authorization.", "Token de sesión que se envía en la cabecera Authorization."],
        secondary: ["Current secondary password for confirming the operation.", "Mot de passe secondaire actuel pour confirmer l’opération.", "操作を確認するための現在の二次パスワードです。", "작업을 확인하는 현재 2차 비밀번호입니다.", "用于确认操作的当前二级密码。", "用於確認操作的目前二級密碼。", "Password secondaria attuale per confermare l’operazione.", "Contraseña secundaria actual para confirmar la operación."],
        statuses: ["Runtime status of each forwarding rule.", "État d’exécution de chaque règle de transfert.", "各転送ルールの稼働状態です。", "각 전달 규칙의 실행 상태입니다.", "各转发规则的运行状态。", "各轉送規則的執行狀態。", "Stato operativo di ciascuna regola di inoltro.", "Estado operativo de cada regla de reenvío."],
        state: ["Listener state. Values include listening, disabled, and error.", "État de l’écoute. Valeurs possibles notamment listening, disabled et error.", "待ち受け状態です。listening、disabled、error などです。", "수신 대기 상태입니다. listening, disabled, error 등이 있습니다.", "监听状态，包括 listening、disabled 和 error。", "監聽狀態，包括 listening、disabled 和 error。", "Stato dell’ascolto. Include listening, disabled ed error.", "Estado de la escucha. Incluye listening, disabled y error."],
        activeConnections: ["Number of currently active forwarded connections.", "Nombre de connexions transférées actuellement actives.", "現在アクティブな転送接続数です。", "현재 활성 전달 연결 수입니다.", "当前活动的转发连接数。", "目前作用中的轉送連線數。", "Numero di connessioni inoltrate attive.", "Número de conexiones reenviadas actualmente activas."],
        accepted: ["Total accepted connections for this listener instance.", "Total de connexions acceptées par cette instance de l’écoute.", "この待ち受けインスタンスで受け付けた接続の累計です。", "이 수신 인스턴스가 수락한 누적 연결 수입니다.", "当前监听实例累计接受的连接数。", "目前監聽執行個體累計接受的連線數。", "Totale delle connessioni accettate da questa istanza di ascolto.", "Total de conexiones aceptadas por esta instancia de escucha."],
        rejected: ["Total rejected connections for this listener instance.", "Total de connexions rejetées par cette instance de l’écoute.", "この待ち受けインスタンスで拒否した接続の累計です。", "이 수신 인스턴스가 거부한 누적 연결 수입니다.", "当前监听实例累计拒绝的连接数。", "目前監聽執行個體累計拒絕的連線數。", "Totale delle connessioni rifiutate da questa istanza di ascolto.", "Total de conexiones rechazadas por esta instancia de escucha."],
        statusError: ["Localized listener error message, or null if there is no error.", "Message d’erreur d’écoute localisé, ou null sans erreur.", "待ち受けエラーの翻訳済みメッセージです。エラーがなければ null です。", "수신 오류의 번역된 메시지입니다. 오류가 없으면 null입니다.", "本地化的监听错误消息。没有错误时为 null。", "本地化的監聽錯誤訊息。沒有錯誤時為 null。", "Messaggio localizzato di errore di ascolto, o null in assenza di errori.", "Mensaje localizado de error de escucha, o null si no hay error."],
        issue: ["Structured error information, omitted when unavailable.", "Informations structurées sur l’erreur, omises si indisponibles.", "エラーの構造化情報です。情報がなければ省略されます。", "구조화된 오류 정보입니다. 없으면 생략됩니다.", "结构化错误信息，无此信息时省略。", "結構化錯誤資訊，沒有資訊時省略。", "Dettagli strutturati dell’errore, omessi se non disponibili.", "Información estructurada del error, omitida si no está disponible."],
        issueCode: ["Machine-readable error code.", "Code d’erreur utilisable par programme.", "プログラムで判定できるエラーコードです。", "프로그램에서 판별할 수 있는 오류 코드입니다.", "供程序识别的错误代码。", "供程式識別的錯誤代碼。", "Codice di errore leggibile dal programma.", "Código de error para uso programático."],
        issueArgs: ["Ordered arguments used to format the error message.", "Arguments ordonnés utilisés pour formater le message d’erreur.", "エラーメッセージに順に埋め込む引数です。", "오류 메시지를 구성하는 순서가 있는 인수입니다.", "按顺序用于生成错误消息的参数。", "依序用於產生錯誤訊息的參數。", "Argomenti ordinati per comporre il messaggio di errore.", "Argumentos ordenados para formatear el mensaje de error."],
        requestError: ["Human-readable error message.", "Message d’erreur lisible.", "利用者向けのエラーメッセージです。", "사용자가 읽을 수 있는 오류 메시지입니다.", "供人阅读的错误消息。", "供人閱讀的錯誤訊息。", "Messaggio di errore leggibile.", "Mensaje de error legible."],
        visitorIp: ["Admin request’s client IP, or null if unavailable.", "IP cliente de la requête d’administration, ou null si indisponible.", "管理リクエストのクライアント IP です。取得できなければ null です。", "관리 요청의 클라이언트 IP이며 확인할 수 없으면 null입니다.", "管理请求的来源 IP，无法确认时为 null。", "管理請求的來源 IP，無法確認時為 null。", "IP client della richiesta di amministrazione, o null se non disponibile.", "IP del cliente de la solicitud de administración, o null si no está disponible."],
        listenAddresses: ["Addresses offered for local listeners, including the IPv4 wildcard.", "Adresses proposées pour l’écoute locale, dont l’adresse générique IPv4.", "ローカル待ち受け用の候補アドレスです。IPv4 ワイルドカードを含みます。", "로컬 수신에 사용할 수 있는 주소 목록입니다. IPv4 와일드카드를 포함합니다.", "本机可供选择的监听地址，包含 IPv4 通配地址。", "本機可供選擇的監聽位址，包含 IPv4 萬用位址。", "Indirizzi disponibili per l’ascolto locale, incluso l’indirizzo jolly IPv4.", "Direcciones ofrecidas para escucha local, incluida la dirección comodín IPv4."],
        pendingApi: ["Saved API endpoint awaiting restart, or null if none.", "Point d’accès API enregistré en attente de redémarrage, ou null s’il n’y en a pas.", "再起動待ちの保存済み API エンドポイントです。なければ null です。", "재시작 대기 중인 저장된 API 엔드포인트입니다. 없으면 null입니다.", "已保存、等待重启生效的 API 访问接口，无此地址时为 null。", "已儲存並等待重新啟動生效的 API 存取介面，沒有此位址時為 null。", "Endpoint API salvato in attesa di riavvio, o null se assente.", "Punto de acceso guardado pendiente de reinicio, o null si no hay ninguno."],
        apiStartupIssue: ["Structured API endpoint startup error. Omitted if there is none.", "Erreur structurée de démarrage du point d’accès. Omise en l’absence d’erreur.", "API エンドポイントの起動エラー情報です。エラーがなければ省略されます。", "구조화된 API 엔드포인트 시작 오류입니다. 없으면 생략됩니다.", "API 访问接口启动失败的结构化信息，无此错误时省略。", "API 存取介面啟動失敗的結構化資訊，沒有此錯誤時省略。", "Errore strutturato di avvio dell’endpoint API, omesso se assente.", "Error estructurado de inicio del punto de acceso, omitido si no lo hay."],
        connections: ["Active forwarded TCP connections for this rule.", "Connexions TCP transférées actives pour cette règle.", "このルールで転送中の TCP 接続です。", "이 규칙의 활성 TCP 전달 연결입니다.", "该规则当前活动的转发 TCP 连接。", "該規則目前作用中的轉送 TCP 連線。", "Connessioni TCP inoltrate attive di questa regola.", "Conexiones TCP reenviadas activas de esta regla."],
        sampledAtMs: ["Sample time in elapsed system milliseconds. Subtract successive samples to calculate rates.", "Instant du relevé en millisecondes depuis le démarrage du système. Soustrayez deux instants pour calculer un débit.", "システムの経過時間（ミリ秒）で表したサンプル時刻です。差分を使って転送速度を求めます。", "시스템 경과 시간(밀리초)으로 표시된 샘플 시점입니다. 연속 샘플의 차이로 전송률을 구합니다.", "以系统启动后的毫秒数记录采样时刻。用两次采样时刻的差计算速率。", "以系統啟動後的毫秒數記錄取樣時刻。用兩次取樣時刻的差計算速率。", "Istante del campione in millisecondi trascorsi dall’avvio del sistema. Sottrai due istanti per calcolare la velocità.", "Momento de la muestra en milisegundos desde el arranque del sistema. Resta dos muestras para calcular la velocidad."],
        trafficRules: ["Traffic counters for each rule.", "Compteurs de trafic par règle.", "ルールごとの通信量カウンターです。", "규칙별 트래픽 카운터입니다.", "各规则的流量计数。", "各規則的流量計數。", "Contatori di traffico per regola.", "Contadores de tráfico de cada regla."],
        epoch: ["Counter generation for this listener. Compare traffic samples within the same epoch. 0 means no active listener.", "Génération des compteurs de cette écoute. Comparez les relevés d’une même génération. 0 indique une écoute inactive.", "待ち受けのカウンター世代です。同じ epoch のサンプルを比較します。0 は待ち受けがないことを示します。", "수신기의 카운터 세대입니다. epoch이 같은 샘플을 비교하세요. 0은 활성 수신기가 없다는 뜻입니다.", "当前监听的计数周期标识。比较流量时使用同一 epoch 的样本。0 表示没有活动监听。", "目前監聽的計數週期識別碼。比較流量時使用同一 epoch 的樣本。0 表示沒有作用中的監聽。", "Generazione dei contatori dell’ascolto. Confronta campioni con lo stesso epoch. 0 indica che non c’è un ascolto attivo.", "Generación de los contadores de escucha. Compara muestras del mismo epoch. 0 indica que no hay escucha activa."],
        upload: ["Cumulative bytes sent from client to backend in this epoch.", "Octets envoyés du client vers le service depuis le début de cette génération.", "この epoch でクライアントからバックエンドへ送信した累計バイト数です。", "이 epoch에서 클라이언트에서 백엔드로 보낸 누적 바이트 수입니다.", "本 epoch 内从客户端发往后端的累计字节数。", "本 epoch 內從用戶端送往後端的累計位元組數。", "Byte inviati dal client al backend in questo epoch.", "Bytes acumulados enviados del cliente al backend en este epoch."],
        download: ["Cumulative bytes sent from backend to client in this epoch.", "Octets envoyés du service vers le client depuis le début de cette génération.", "この epoch でバックエンドからクライアントへ送信した累計バイト数です。", "이 epoch에서 백엔드에서 클라이언트로 보낸 누적 바이트 수입니다.", "本 epoch 内从后端发往客户端的累计字节数。", "本 epoch 內從後端送往用戶端的累計位元組數。", "Byte inviati dal backend al client in questo epoch.", "Bytes acumulados enviados del backend al cliente en este epoch."],
        resources: ["Resource metrics for the PortMapService process.", "Mesures de ressources du processus PortMapService.", "PortMapService プロセスのリソース指標です。", "PortMapService 프로세스의 리소스 지표입니다.", "PortMapService 进程的资源指标。", "PortMapService 程序的資源指標。", "Metriche delle risorse del processo PortMapService.", "Métricas de recursos del proceso PortMapService."],
        cpu: ["CPU usage normalized to available logical processors, 0–100%. null until two usable samples exist or if unavailable.", "Utilisation CPU rapportée aux processeurs logiques disponibles, de 0 à 100 %. null sans deux relevés valides ou si indisponible.", "利用可能な論理プロセッサ全体に対する CPU 使用率（0～100%）です。有効なサンプルが 2 件ない場合などは null です。", "사용 가능한 논리 프로세서 기준 CPU 사용률(0–100%)입니다. 유효한 샘플이 두 개 없거나 측정할 수 없으면 null입니다.", "按可用逻辑处理器归一化的 CPU 使用率，范围为 0–100%。不足两次有效采样或无法获取时为 null。", "以可用邏輯處理器正規化的 CPU 使用率，範圍為 0–100%。不足兩次有效取樣或無法取得時為 null。", "Uso della CPU normalizzato sui processori logici disponibili, da 0 a 100%. null senza due campioni validi o se indisponibile.", "Uso de CPU normalizado por procesadores lógicos disponibles, 0–100 %. null sin dos muestras válidas o si no está disponible."],
        memory: ["Process working set in bytes, or null if unavailable.", "Mémoire de travail du processus en octets, ou null si indisponible.", "プロセスのワーキングセット（バイト）です。取得できなければ null です。", "프로세스 작업 집합의 바이트 수입니다. 측정할 수 없으면 null입니다.", "进程物理内存工作集，单位为字节。无法获取时为 null。", "程序實體記憶體工作集，單位為位元組。無法取得時為 null。", "Working set del processo in byte, o null se non disponibile.", "Conjunto de trabajo del proceso en bytes, o null si no está disponible."],
        sockets: ["Number of in-flight socket operations for forwarding and target probes.", "Nombre d’opérations socket en cours pour le transfert et les tests de cibles.", "転送とターゲット確認で進行中のソケット操作数です。", "전달과 대상 검사에서 진행 중인 소켓 작업 수입니다.", "转发和目标检测中尚未完成的套接字操作数。", "轉送和目標檢查中尚未完成的通訊端作業數。", "Numero di operazioni socket in corso per inoltro e verifiche delle destinazioni.", "Número de operaciones de socket en curso para el reenvío y las pruebas de destino."],
        threads: ["Number of OS threads in the process, or null if unavailable.", "Nombre de threads système du processus, ou null si indisponible.", "プロセスの OS スレッド数です。取得できなければ null です。", "프로세스의 OS 스레드 수입니다. 측정할 수 없으면 null입니다.", "进程的操作系统线程数，无法获取时为 null。", "程序的作業系統執行緒數，無法取得時為 null。", "Numero di thread del sistema operativo del processo, o null se non disponibile.", "Número de hilos del sistema operativo en el proceso, o null si no está disponible."],
        offset: ["Zero-based index where the batch begins.", "Indice de départ du lot, à partir de zéro.", "バッチの開始位置です。0 から数えます。", "0부터 시작하는 배치 시작 위치입니다.", "本批起始位置，从 0 开始计数。", "本批起始位置，從 0 開始計數。", "Indice di inizio del lotto, a partire da zero.", "Índice de inicio del lote, desde cero."],
        nextOffset: ["Offset for the next batch, or null when complete.", "Indice du lot suivant, ou null une fois terminé.", "次のバッチの開始位置です。完了時は null です。", "다음 배치의 시작 위치입니다. 완료되면 null입니다.", "下一批的起始位置，全部完成时为 null。", "下一批的起始位置，全部完成時為 null。", "Indice del lotto successivo, o null al termine.", "Índice del lote siguiente, o null al terminar."],
        total: ["Total saved targets in this revision.", "Nombre total de cibles enregistrées dans cette révision.", "このリビジョンで保存済みの転送先の総数です。", "이 수정 번호에서 저장된 전체 대상 수입니다.", "此修订版本中已保存的目标总数。", "此修訂版本中已儲存的目標總數。", "Numero totale di destinazioni salvate in questa revisione.", "Número total de destinos guardados en esta revisión."],
        results: ["Results for the requested batch.", "Résultats du lot demandé.", "要求したバッチの結果です。", "요청한 배치의 결과입니다.", "当前批次的检测结果。", "目前批次的檢查結果。", "Risultati del lotto richiesto.", "Resultados del lote solicitado."],
        probeStatus: ["TCP probe result: reachable, unreachable, timeout, or error.", "Résultat du test TCP : reachable, unreachable, timeout ou error.", "TCP 確認結果です。reachable、unreachable、timeout、error のいずれかです。", "TCP 검사 결과입니다. reachable, unreachable, timeout, error 중 하나입니다.", "TCP 检测结果，取值为 reachable、unreachable、timeout 或 error。", "TCP 檢查結果，值為 reachable、unreachable、timeout 或 error。", "Risultato del test TCP: reachable, unreachable, timeout o error.", "Resultado de la prueba TCP: reachable, unreachable, timeout o error."],
        elapsedMs: ["Time taken by the probe, in milliseconds.", "Durée du test en millisecondes.", "確認にかかった時間（ミリ秒）です。", "검사 소요 시간(밀리초)입니다.", "本次检测耗时，单位为毫秒。", "本次檢查耗時，單位為毫秒。", "Durata della verifica in millisecondi.", "Duración de la prueba en milisegundos."],
        probeReason: ["Machine-readable reason for a failure or timeout. null on success.", "Raison exploitable par programme d’un échec ou d’un délai dépassé. null en cas de succès.", "失敗またはタイムアウトの理由を示すコードです。成功時は null です。", "실패 또는 시간 초과 원인을 나타내는 코드입니다. 성공하면 null입니다.", "失败或超时的原因代码，检测成功时为 null。", "失敗或逾時的原因代碼，檢查成功時為 null。", "Codice della causa di un errore o timeout. null in caso di successo.", "Código del motivo de un error o un tiempo de espera agotado. null si tiene éxito."],
        remoteEndpoint: ["Destination IP and TCP port actually reached, or null if no endpoint was recorded.", "IP et port TCP de la destination connectée, ou null si non enregistrés.", "実際に接続した先の IP と TCP ポートです。記録がなければ null です。", "실제로 접속한 대상 IP와 TCP 포트입니다. 기록이 없으면 null입니다.", "实际连到的目标 IP 和 TCP 端口，未记录时为 null。", "實際連到的目標 IP 和 TCP 連接埠，未記錄時為 null。", "IP e porta TCP raggiunti, o null se non registrati.", "IP y puerto TCP realmente alcanzados, o null si no se registraron."],
        timeoutMs: ["Probe deadline in milliseconds, covering DNS resolution and TCP connection.", "Délai du test en millisecondes, couvrant la résolution DNS et la connexion TCP.", "DNS 解決と TCP 接続に対する確認の制限時間（ミリ秒）です。", "DNS 확인과 TCP 연결을 포함하는 검사 제한 시간(밀리초)입니다.", "检测时限，单位为毫秒，覆盖 DNS 解析和 TCP 建连。", "檢查時限，單位為毫秒，涵蓋 DNS 解析及 TCP 建立連線。", "Tempo limite della verifica in millisecondi, inclusi risoluzione DNS e connessione TCP.", "Límite de la prueba en milisegundos, incluida la resolución DNS y la conexión TCP."],
        activeAdminAddress: ["IP address of the running admin listener.", "Adresse IP de l’écoute d’administration active.", "稼働中の管理用待ち受け IP アドレスです。", "실행 중인 관리 수신기의 IP 주소입니다.", "管理后台当前生效的监听 IP。", "管理後台目前生效的監聽 IP。", "Indirizzo IP del listener di amministrazione attivo.", "Dirección IP de la escucha de administración activa."],
        activeAdminPort: ["TCP port of the running admin listener.", "Port TCP de l’écoute d’administration active.", "稼働中の管理用待ち受け TCP ポートです。", "실행 중인 관리 수신기의 TCP 포트입니다.", "管理后台当前生效的监听 TCP 端口。", "管理後台目前生效的監聽 TCP 連接埠。", "Porta TCP del listener di amministrazione attivo.", "Puerto TCP de la escucha de administración activa."],
        activeApiAddress: ["IP address of the running API access endpoint. null if inactive.", "Adresse IP du point d’accès à l’API actif. null s’il est inactif.", "稼働中の API アクセスエンドポイントの IP アドレスです。停止中は null です。", "실행 중인 API 접속 엔드포인트의 IP 주소입니다. 비활성이면 null입니다.", "API 访问接口 当前生效的监听 IP，未启用时为 null。", "API 存取介面 目前生效的監聽 IP，未啟用時為 null。", "Indirizzo IP dell’endpoint di accesso all’API attivo. null se inattivo.", "Dirección IP del punto de acceso activo a la API. null si está inactivo."],
        activeApiPort: ["TCP port of the running API access endpoint. null if inactive.", "Port TCP du point d’accès à l’API actif. null s’il est inactif.", "稼働中の API アクセスエンドポイントの TCP ポートです。停止中は null です。", "실행 중인 API 접속 엔드포인트의 TCP 포트입니다. 비활성이면 null입니다.", "API 访问接口 当前生效的监听 TCP 端口，未启用时为 null。", "API 存取介面 目前生效的監聽 TCP 連接埠，未啟用時為 null。", "Porta TCP dell’endpoint di accesso all’API attivo. null se inattivo.", "Puerto TCP del punto de acceso activo a la API. null si está inactivo."],
        savedAdminAddress: ["Admin listener IPv4 or IPv6 address to use after restart.", "Adresse IPv4 ou IPv6 de l’écoute d’administration après redémarrage.", "再起動後に使用する管理用待ち受け IPv4 または IPv6 アドレスです。", "재시작 후 사용할 관리 수신기의 IPv4 또는 IPv6 주소입니다.", "重启后使用的管理后台 IPv4 或 IPv6 监听地址。", "重新啟動後使用的管理後台 IPv4 或 IPv6 監聽位址。", "Indirizzo IPv4 o IPv6 del listener di amministrazione da usare dopo il riavvio.", "Dirección IPv4 o IPv6 de la escucha de administración después del reinicio."],
        savedAdminPort: ["Admin listener TCP port to use after restart, 1–65535.", "Port TCP de l’écoute d’administration après redémarrage, de 1 à 65535.", "再起動後に使用する管理用待ち受け TCP ポートです。1～65535 です。", "재시작 후 사용할 관리 수신기의 TCP 포트입니다. 범위는 1–65535입니다.", "重启后使用的管理后台 TCP 监听端口，范围为 1–65535。", "重新啟動後使用的管理後台 TCP 監聽連接埠，範圍為 1–65535。", "Porta TCP del listener di amministrazione dopo il riavvio, da 1 a 65535.", "Puerto TCP de la escucha de administración después del reinicio, de 1 a 65535."],
        savedApiAddress: ["API access endpoint IPv4 or IPv6 address to use after restart. Set to null together with apiPort to leave it disabled.", "Adresse IPv4 ou IPv6 du point d’accès à l’API après redémarrage. Indiquez null pour ce champ et apiPort pour le désactiver.", "再起動後に使用する API アクセスエンドポイントの IPv4 または IPv6 アドレスです。無効にするには apiPort とともに null にします。", "재시작 후 사용할 API 접속 엔드포인트의 IPv4 또는 IPv6 주소입니다. 비활성화하려면 apiPort와 함께 null로 설정하세요.", "重启后使用的 API 访问接口 IPv4 或 IPv6 地址。与 apiPort 同为 null 表示不启用。", "重新啟動後使用的 API 存取介面 IPv4 或 IPv6 位址。與 apiPort 同為 null 表示不啟用。", "Indirizzo IPv4 o IPv6 dell’endpoint API dopo il riavvio. Usa null qui e in apiPort per disattivarlo.", "Dirección IPv4 o IPv6 del punto de acceso después del reinicio. Usa null aquí y en apiPort para desactivarlo."],
        savedApiPort: ["API access endpoint TCP port to use after restart, 1–65535. Set to null together with apiAddress to leave it disabled.", "Port TCP du point d’accès à l’API après redémarrage, de 1 à 65535. Indiquez null pour ce champ et apiAddress pour le désactiver.", "再起動後に使用する API アクセスエンドポイントの TCP ポートです。1～65535。無効にするには apiAddress とともに null にします。", "재시작 후 사용할 API 접속 엔드포인트의 TCP 포트입니다. 범위는 1–65535입니다. 비활성화하려면 apiAddress와 함께 null로 설정하세요.", "重启后使用的 API 访问接口 TCP 端口，范围为 1–65535。与 apiAddress 同为 null 表示不启用。", "重新啟動後使用的 API 存取介面 TCP 連接埠，範圍為 1–65535。與 apiAddress 同為 null 表示不啟用。", "Porta TCP dell’endpoint API dopo il riavvio, da 1 a 65535. Usa null qui e in apiAddress per disattivarlo.", "Puerto TCP del punto de acceso después del reinicio, de 1 a 65535. Usa null aquí y en apiAddress para desactivarlo."],
        passwordPending: ["true if a password change has been saved and awaits restart.", "true si un changement de mot de passe enregistré attend le redémarrage.", "保存済みのパスワード変更が再起動待ちの場合は true です。", "저장된 비밀번호 변경이 재시작 대기 중이면 true입니다.", "已保存的密码变更等待重启生效时为 true。", "已儲存的密碼變更等待重新啟動生效時為 true。", "true se una modifica delle password salvata è in attesa del riavvio.", "true si hay un cambio de contraseña guardado pendiente de reinicio."],
        newLogin: ["New login password. Omit, send null, or send an empty string to keep it.", "Nouveau mot de passe de connexion. Omettez ce champ, envoyez null ou une chaîne vide pour conserver le mot de passe.", "新しいログインパスワードです。変更しない場合は省略するか、null または空文字列を指定します。", "새 로그인 비밀번호입니다. 유지하려면 생략하거나 null 또는 빈 문자열을 보내세요.", "新登录密码。省略、传 null 或空字符串可保留原密码。", "新登入密碼。省略、傳 null 或空字串可保留原密碼。", "Nuova password di accesso. Ometti il campo o invia null o una stringa vuota per mantenerla.", "Contraseña de inicio de sesión nueva. Omite el campo o envía null o una cadena vacía para conservarla."],
        newSecondary: ["New secondary password. Omit, send null, or send an empty string to keep it.", "Nouveau mot de passe secondaire. Omettez ce champ, envoyez null ou une chaîne vide pour conserver le mot de passe.", "新しい二次パスワードです。変更しない場合は省略するか、null または空文字列を指定します。", "새 2차 비밀번호입니다. 유지하려면 생략하거나 null 또는 빈 문자열을 보내세요.", "新二级密码。省略、传 null 或空字符串可保留原密码。", "新二級密碼。省略、傳 null 或空字串可保留原密碼。", "Nuova password secondaria. Ometti il campo o invia null o una stringa vuota per mantenerla.", "Contraseña secundaria nueva. Omite el campo o envía null o una cadena vacía para conservarla."],
        keys: ["Metadata for all active API keys.", "Métadonnées de toutes les clés API actives.", "有効な API キーすべてのメタデータです。", "활성 API 키 전체의 메타데이터입니다.", "所有有效 API Key 的元数据。", "所有有效 API 金鑰的中繼資料。", "Metadati di tutte le chiavi API attive.", "Metadatos de todas las claves de API activas."],
        keyId: ["API key ID as a 32-digit hexadecimal GUID without hyphens.", "ID de la clé API, un GUID de 32 chiffres hexadécimaux sans tirets.", "ハイフンなしの 32 桁の 16 進 GUID で表す API キー ID です。", "하이픈 없는 32자리 16진수 GUID 형식의 API 키 ID입니다.", "API Key 标识，格式为不含连字符的 32 位十六进制 GUID。", "API 金鑰識別碼，格式為不含連字號的 32 位十六進位 GUID。", "ID della chiave API in formato GUID esadecimale di 32 cifre senza trattini.", "ID de la clave de API como GUID hexadecimal de 32 dígitos sin guiones."],
        keyName: ["Display name of the API key. For creation, use 1–80 characters after trimming, without control characters.", "Nom de la clé API. À la création, utilisez de 1 à 80 caractères après suppression des espaces de bord, sans caractères de contrôle.", "API キーの表示名です。作成時は前後の空白を除いて 1～80 文字で、制御文字は使えません。", "API 키의 표시 이름입니다. 생성 시 앞뒤 공백을 제거한 뒤 1–80자여야 하며 제어 문자는 사용할 수 없습니다.", "API Key 的显示名称。创建时去除首尾空白后为 1–80 个字符，且不得包含控制字符。", "API 金鑰的顯示名稱。建立時移除前後空白後為 1–80 個字元，且不得包含控制字元。", "Nome visualizzato della chiave API. Alla creazione, usa 1–80 caratteri dopo aver rimosso gli spazi ai bordi, senza caratteri di controllo.", "Nombre visible de la clave. Para crearla, usa de 1 a 80 caracteres tras quitar los espacios de los extremos, sin caracteres de control."],
        keyCreated: ["UTC creation time in ISO 8601 format.", "Date et heure de création UTC au format ISO 8601.", "ISO 8601 形式の作成日時（UTC）です。", "ISO 8601 형식의 UTC 생성 시각입니다.", "ISO 8601 格式的 UTC 创建时间。", "ISO 8601 格式的 UTC 建立時間。", "Data e ora UTC di creazione in formato ISO 8601.", "Fecha y hora UTC de creación en formato ISO 8601."],
        keySecret: ["API key secret returned only on creation. Send it in X-API-Key.", "Secret de la clé API, renvoyé uniquement à la création. Envoyez-le dans X-API-Key.", "作成時にのみ返される秘密値です。X-API-Key で送信します。", "생성 시에만 반환되는 API 키 비밀 값입니다. X-API-Key에 넣어 보냅니다.", "仅在创建时返回的明文密钥，调用时放入 X-API-Key。", "僅在建立時回傳的明文金鑰，呼叫時放入 X-API-Key。", "Segreto della chiave API, restituito solo alla creazione. Invialo in X-API-Key.", "Secreto de la clave de API, devuelto solo al crearla. Envíalo en X-API-Key."],
        generatedId: ["ID assigned by the service. A client-supplied rule.id is ignored.", "ID attribué par le service. Un rule.id fourni par le client est ignoré.", "サービスが割り当てる ID です。クライアントが指定した rule.id は無視されます。", "서비스가 부여하는 ID입니다. 클라이언트가 지정한 rule.id는 무시합니다.", "由服务分配的 ID。客户端传入的 rule.id 会被忽略。", "由服務分配的 ID。用戶端傳入的 rule.id 會被忽略。", "ID assegnato dal servizio. Un rule.id inviato dal client viene ignorato.", "ID asignado por el servicio. Si el cliente envía rule.id, se ignora."],
    };

    const mount = document.getElementById("service-api-docs");
    if (!mount) return;

    for (const [index, locale] of locales.entries()) {
        Object.assign(globalThis.portMapUiMessages[locale], Object.fromEntries(
            Object.entries(labels).map(([key, values]) => [key, values[index]])), Object.fromEntries(
            Object.entries(fieldLabels).map(([key, values]) => [`apiFields.${key}`, values[index]])));
    }

    const escapeHtml = (value) => value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;");
    const code = (value) => `<code>${escapeHtml(value)}</code>`;
    const json = (value) => JSON.stringify(value, null, 2);
    const paragraph = (key) => `<p data-i18n="${key}"></p>`;
    const examples = (content) => `<dl class="service-lookup-examples">${content}</dl>`;
    const details = (summary, content, open = false) => `
        <details class="service-lookup-guide"${open ? " open" : ""}><summary>${summary}</summary>${content}</details>`;
    const translated = (key) => `<span data-i18n="${key}"></span>`;
    const sample = (label, content) => `<div><dt>${label}</dt><dd>${content}</dd></div>`;
    const group = (label, notes, content) => details(translated(label), notes.map(paragraph).join("") + content);
    const fieldText = (key) => translated(`apiFields.${key}`);

    function fieldTable(section, fields, input = false) {
        const rows = fields.map(([name, type, meanings, presence]) => {
            const descriptions = (Array.isArray(meanings) ? meanings : [meanings]).map(fieldText).join(" ");
            const marker = input ? presence ?? "required" : presence === "omitted" ? "optional" : "";
            const fieldName = code(name).replaceAll(".", ".<wbr>");
            return `<tr role="row"><th scope="row" role="rowheader">${fieldName}<br><small>${code(type)}${marker ? ` · ${fieldText(marker)}` : ""}</small></th><td role="cell">${descriptions}</td></tr>`;
        });
        return `<table class="api-fields-table" role="table"><caption>${fieldText(section)}</caption><thead><tr>
            <th scope="col">${fieldText("name")}</th><th scope="col">${fieldText("meaning")}</th></tr></thead>
            <tbody role="rowgroup">${rows.join("")}</tbody></table>`;
    }

    function fieldReference({ headers, path, query, request, response }) {
        const sections = [
            ["headers", headers], ["path", path], ["query", query], ["request", request], ["response", response]
        ].filter(([, fields]) => fields?.length);
        return details(fieldText("fields"), sections.map(([label, fields]) => fieldTable(label, fields, label !== "response")).join(""));
    }

    function operation(method, path, { auth, query = "", requestPath = path, body, notes, status = 200, response, fields }) {
        const route = `${method} ${path}`;
        const requestLines = [`${method} ${requestPath}${query}`];
        const headers = [];
        if (auth) {
            requestLines.push(auth.example);
            headers.push(auth.field);
        }
        if (body !== undefined) {
            requestLines.push("Content-Type: application/json", "", json(body));
            headers.push(["Content-Type", "application/json", "contentType"]);
        }
        const responseLabel = `${translated("docsResponse")} (HTTP ${status})`;
        const responseContent = response === undefined ? translated("docsNoContent") : code(json(response));
        return details(code(route), notes.map(paragraph).join("") + examples(
            sample(translated("serviceLookupExample"), code(requestLines.join("\n"))) + sample(responseLabel, responseContent)) +
            fieldReference({ headers, ...fields }));
    }

    const nested = (parent, fields) => fields.map(([name, ...field]) => [`${parent}.${name}`, ...field]);
    const mappingRevision = ["revision", "int64", "mappingRevision"];
    const serviceRevision = ["revision", "int64", "serviceRevision"];
    const ruleIdField = ["id", "string", "ruleId"];
    const ruleParameter = ["ruleId", "string", "ruleReference"];
    const secondaryField = ["secondaryPassword", "string", "secondary"];
    const clientFields = [["ip", "string", "clientIp"], ["port", "integer", "clientPort"]];
    const keyId = ["id", "string", "keyId"];
    const keyName = ["name", "string", "keyName"];
    const keyFields = [keyId, keyName, ["createdAt", "string", "keyCreated"]];
    const issueFields = [["code", "string", "issueCode"], ["args", "string[]", "issueArgs"]];
    const issueAt = (name, meaning = "issue") => [[name, "object", meaning, "omitted"], ...nested(name, issueFields)];
    const errorFields = [["error", "string", "requestError"], ...issueAt("issue")];

    const ruleValues = [
        ["name", "string", "ruleName", "optional"], ["enabled", "boolean", "ruleEnabled", "optional"],
        ["listenAddress", "string", "ruleListenAddress", "optional"], ["listenPort", "integer", "ruleListenPort"],
        ["targetHost", "string", "ruleTargetHost"], ["targetPort", "integer", "ruleTargetPort"],
        ["allow", "string[]", "allow", "optional"], ["deny", "string[]", "deny", "optional"],
        ["autoBanLimit", "integer", "autoBanLimit", "optional"], ["autoBanMinutes", "number", "autoBanMinutes", "optional"],
        ["maxConnections", "integer", "maxConnections", "optional"], ["legacyXor", "boolean", "legacyXor", "optional"]
    ];
    const mappingSettings = [
        mappingRevision, ["idleTimeoutSeconds", "integer", "idleTimeout", "optional"], ["globalAllow", "string[]", "allow", "optional"],
        ["globalDeny", "string[]", "deny", "optional"], ["mappings", "object[]", "rules", "optional"],
        ...nested("mappings[]", [ruleIdField, ...ruleValues])
    ];
    const activeConnections = ["activeConnections", "integer", "activeConnections"];
    const stateFields = [
        ["settings", "object", "settings"], ...nested("settings", [
            ...mappingSettings, ["migratedApiPort", "string", "migratedApi", "omitted"]
        ]),
        ["statuses", "object[]", "statuses"], ...nested("statuses[]", [
            ruleIdField, ["state", "string", "state"], activeConnections, ["acceptedConnections", "int64", "accepted"],
            ["rejectedConnections", "int64", "rejected"], ["error", "string | null", "statusError"], ...issueAt("issue")
        ]),
        ["visitorIp", "string | null", "visitorIp"], ["listenAddresses", "string[]", "listenAddresses"],
        ["pendingApiPort", "string | null", "pendingApi"], ...issueAt("apiStartupIssue", "apiStartupIssue")
    ];
    const trafficFields = [
        mappingRevision, ["sampledAtMs", "int64", "sampledAtMs"], ["rules", "object[]", "trafficRules"],
        ...nested("rules[]", [ruleIdField, ["epoch", "int64", "epoch"], activeConnections,
            ["uploadBytes", "int64", "upload"], ["downloadBytes", "int64", "download"]]),
        ["resources", "object", "resources"], ...nested("resources", [
            ["cpuPercent", "number | null", "cpu"], ["workingSetBytes", "int64 | null", "memory"],
            ["pendingSocketOperations", "integer", "sockets"], ["threadCount", "integer | null", "threads"]
        ])
    ];
    const probeFields = [
        mappingRevision, ["nextOffset", "integer | null", "nextOffset"], ["total", "integer", "total"], ["results", "object[]", "results"],
        ...nested("results[]", [
            ruleIdField, ["status", "string", "probeStatus"], ["elapsedMs", "int64", "elapsedMs"],
            ["reason", "string | null", "probeReason"], ["remoteEndpoint", "string | null", "remoteEndpoint"],
            ["timeoutMs", "integer", "timeoutMs"]
        ])
    ];
    const serviceAddresses = [
        ["adminAddress", "string", "savedAdminAddress"], ["adminPort", "integer", "savedAdminPort"],
        ["apiAddress", "string | null", "savedApiAddress"], ["apiPort", "integer | null", "savedApiPort"]
    ];
    const serviceFields = [
        serviceRevision, ["activeAdminAddress", "string", "activeAdminAddress"], ["activeAdminPort", "integer", "activeAdminPort"],
        ["activeApiAddress", "string | null", "activeApiAddress"], ["activeApiPort", "integer | null", "activeApiPort"],
        ...serviceAddresses, ["migratedApiPort", "string | null", "migratedApi"], ["passwordRestartPending", "boolean", "passwordPending"],
        ...issueAt("apiStartupIssue", "apiStartupIssue")
    ];
    const listFields = [mappingRevision, ["entries", "string[]", "entries"]];

    const lookupPath = "/api/clientendpoint";
    const lookup = details(code(`GET ${lookupPath}`), paragraph("serviceLookupParameters") + paragraph("docsLookupSmtp") + examples(
        sample(translated("serviceLookupExample"),
            code(`GET http://192.0.2.10:10001${lookupPath}?ip=192.0.2.20&port=49152\nGET http://[2001:db8::10]:10001${lookupPath}?ip=2001%3Adb8%3A%3A20&port=49152`) +
            paragraph("serviceLookupReplaceHost")) +
        sample(translated("serviceLookupFound"), code('{"found":true,"ip":"203.0.113.8","port":5555}')) +
        sample(translated("serviceLookupNotFound"), code('{"found":false,"ip":null,"port":0}'))
    ) + paragraph("serviceLookupInvalid") + fieldReference({
        query: [["ip", "string", "lookupIp"], ["port", "integer", "lookupPort"]],
        response: [["found", "boolean", "found"], ["ip", "string | null", ["clientIp", "ipMiss"]], ["port", "integer", ["clientPort", "portMiss"]]]
    }));

    const apiKey = { example: "X-API-Key: <api-key>", field: ["X-API-Key", "string", "apiKeyHeader"] };
    const bearer = { example: "Authorization: Bearer <token>", field: ["Authorization", "string", "bearerHeader"] };
    const secondaryPassword = "<current-secondary-password>";
    const ruleInput = { name: "SMTP example", listenAddress: "192.0.2.10", listenPort: 2525, targetHost: "192.0.2.20", targetPort: 25 };
    const ruleId = "11111111111111111111111111111111";
    const ruleQuery = `?ruleId=${encodeURIComponent(ruleId)}`;
    const rule = { id: ruleId, ...ruleInput, enabled: true, allow: [], deny: [], autoBanLimit: 0, autoBanMinutes: 30,
        maxConnections: 256, legacyXor: false };
    const revision = 7;
    const settings = { revision, idleTimeoutSeconds: 1200, globalAllow: [], globalDeny: [], mappings: [rule] };
    const state = {
        settings,
        statuses: [{ id: ruleId, state: "listening", activeConnections: 1, acceptedConnections: 1, rejectedConnections: 0, error: null }],
        visitorIp: "192.0.2.30",
        listenAddresses: ["0.0.0.0", "127.0.0.1", "192.0.2.10"],
        pendingApiPort: null
    };
    const service = { revision: 2, activeAdminAddress: "192.0.2.10", activeAdminPort: 9080, activeApiAddress: "192.0.2.10",
        activeApiPort: 10001, adminAddress: "192.0.2.10", adminPort: 9080, apiAddress: "192.0.2.10",
        apiPort: 10001, migratedApiPort: null, passwordRestartPending: false };
    const updatedState = { ...state, settings: { ...settings, revision: revision + 1, idleTimeoutSeconds: 900 } };
    const traffic = {
        revision, sampledAtMs: 250000,
        rules: [{ id: ruleId, epoch: 1, activeConnections: 1, uploadBytes: 256, downloadBytes: 128 }],
        resources: { cpuPercent: 0.5, workingSetBytes: 24772608, pendingSocketOperations: 3, threadCount: 12 }
    };

    const rulesPath = "/api/management/rules";
    const automation = [
        operation("GET", rulesPath, { auth: apiKey, notes: ["docsReadRules"], response: { revision, rules: [rule] },
            fields: { response: [mappingRevision, ["rules", "object[]", "rules"], ...nested("rules[]", [ruleIdField, ...ruleValues])] } }),
        operation("POST", rulesPath, { auth: apiKey, body: { revision, rule: ruleInput }, notes: ["docsAddRule"], status: 201,
            response: { revision: revision + 1, id: "22222222222222222222222222222222" },
            fields: { request: [mappingRevision, ["rule", "object", "rule"], ...nested("rule", ruleValues)],
                response: [mappingRevision, ["id", "string", "generatedId"]] } }),
        operation("DELETE", rulesPath, { auth: apiKey, query: `${ruleQuery}&revision=${revision}`, notes: ["docsRemoveRule", "docsRuleQuery"],
            response: { revision: revision + 1 }, fields: { query: [ruleParameter, mappingRevision], response: [mappingRevision] } })
    ];
    for (const scope of ["global", "rules"]) {
        for (const list of ["whitelist", "blacklist"]) {
            const path = `/api/management/${scope}/${list}`;
            const query = scope === "rules" ? ruleQuery : "";
            const queryNotes = query ? ["docsRuleQuery"] : [];
            const fields = { query: query ? [ruleParameter] : [], response: listFields };
            const entries = list === "whitelist" ? ["198.51.100.0/24"] : ["203.0.113.50-203.0.113.59"];
            const replacement = list === "whitelist" ? ["192.0.2.30", "2001:db8::/32"] : [];
            automation.push(
                operation("GET", path, { auth: apiKey, query, notes: ["docsReadList", ...queryNotes], response: { revision, entries }, fields }),
                operation("PUT", path, { auth: apiKey, query, notes: ["docsReplaceList", ...queryNotes],
                    body: { revision, entries: replacement }, response: { revision: revision + 1, entries: replacement },
                    fields: { ...fields, request: listFields } }));
        }
    }

    const sessions = [
        operation("POST", "/api/login", { body: { password: "<login-password>" }, notes: ["docsLogin"], response: { token: "<token>" },
            fields: { request: [["password", "string", "loginPassword"]], response: [["token", "string", "loginToken"]] } }),
        operation("POST", "/api/logout", { auth: bearer, notes: ["docsLogout"], status: 204 }),
        operation("GET", "/api/state", { auth: bearer, notes: ["docsState"], response: state, fields: { response: stateFields } }),
        operation("GET", "/api/traffic", { auth: bearer, notes: ["docsTraffic"], response: traffic, fields: { response: trafficFields } }),
        operation("GET", "/api/connections", { auth: bearer, query: ruleQuery, notes: ["docsConnections", "docsRuleQuery"],
            response: { id: ruleId, connections: [{ ip: "198.51.100.8", port: 49152 }] },
            fields: { query: [ruleParameter],
                response: [ruleIdField, ["connections", "object[]", "connections"], ...nested("connections[]", clientFields)] } }),
        operation("POST", "/api/targets/probe", { auth: bearer, body: { revision, offset: 0 }, notes: ["docsProbe"],
            response: { revision, nextOffset: null, total: 1, results: [
                { id: ruleId, status: "reachable", elapsedMs: 2, reason: null, remoteEndpoint: "192.0.2.20:25", timeoutMs: 10000 }
            ] }, fields: { request: [mappingRevision, ["offset", "integer", "offset"]], response: probeFields } }),
        operation("PUT", "/api/settings", { auth: bearer, body: { settings: { ...settings, idleTimeoutSeconds: 900 }, secondaryPassword },
            notes: ["docsSaveSettings", "docsSecondary"], response: updatedState,
            fields: { request: [["settings", "object", "settings"], ...nested("settings", mappingSettings), secondaryField], response: stateFields } }),
        operation("GET", "/api/service-settings", { auth: bearer, notes: ["docsReadService"], response: service, fields: { response: serviceFields } }),
        operation("PUT", "/api/service-settings", { auth: bearer, body: { revision: service.revision, adminAddress: service.adminAddress,
            adminPort: service.adminPort, apiAddress: service.apiAddress, apiPort: service.apiPort, secondaryPassword,
            loginPassword: null, newSecondaryPassword: null }, notes: ["docsSaveService", "docsSecondary"],
            response: { ...service, revision: service.revision + 1 },
            fields: { request: [serviceRevision, ...serviceAddresses, secondaryField,
                ["loginPassword", "string | null", "newLogin", "optional"], ["newSecondaryPassword", "string | null", "newSecondary", "optional"]],
                response: serviceFields } })
    ];

    const keysPath = "/api/api-keys";
    const key = { id: "44444444444444444444444444444444", name: "example automation", createdAt: "2026-01-01T00:00:00+00:00" };
    const keys = [
        operation("GET", keysPath, { auth: bearer, notes: ["docsListKeys"], response: { keys: [key] },
            fields: { response: [["keys", "object[]", "keys"], ...nested("keys[]", keyFields)] } }),
        operation("POST", keysPath, { auth: bearer, body: { name: key.name, secondaryPassword }, notes: ["docsCreateKey", "docsSecondary"],
            status: 201, response: { ...key, key: "<api-key>" },
            fields: { request: [keyName, secondaryField], response: [...keyFields, ["key", "string", "keySecret"]] } }),
        operation("DELETE", `${keysPath}/{id}`, { auth: bearer, requestPath: `${keysPath}/${key.id}`, body: { secondaryPassword },
            notes: ["docsRevokeKey", "docsSecondary"], status: 204, fields: { path: [keyId], request: [secondaryField] } })
    ];

    mount.innerHTML = details(translated("serviceLookupGuide"), [
        group("docsLookupGroup", ["serviceLookupListener"], lookup),
        group("docsAutomationGroup", ["docsKeyAuth", "docsJson", "docsMappingRevision"], automation.join("")),
        group("docsSessionGroup", ["docsSessionAuth", "docsJson"], sessions.join("")),
        group("docsKeysGroup", ["docsSessionAuth", "docsJson", "docsKeyUnavailable"], keys.join("")),
        details(fieldText("errorResponse"), paragraph("apiFields.errorIntro") + fieldTable("errorResponse", errorFields))
    ].join(""), true);
    globalThis.portMapI18n.apply(mount);
})();
