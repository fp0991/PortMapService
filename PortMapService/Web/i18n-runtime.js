"use strict";

(() => {
    const languages = ["zh-CN", "zh-TW", "en", "fr", "ja", "ko", "it", "es"];
    const defaultLanguage = languages[0];
    const storageKey = "portmap-language";
    // The entries use the same language order as languages.
    const dynamicMessages = {
        liveActionDelete: ["删除", "刪除", "Delete", "Supprimer", "削除", "삭제", "Elimina", "Eliminar"],
        liveActionDisable: ["停用", "停用", "Disable", "Désactiver", "無効化", "비활성화", "Disattiva", "Desactivar"],
        liveActionEdit: ["编辑", "編輯", "Edit", "Modifier", "編集", "편집", "Modifica", "Editar"],
        liveActionEnable: ["启用", "啟用", "Enable", "Activer", "有効化", "활성화", "Attiva", "Activar"],
        liveAllowVisitor: ["加入白名单", "加入允許清單", "Add to allowlist", "Ajouter aux autorisations", "許可リストに追加", "허용 목록에 추가", "Aggiungi alle autorizzazioni", "Añadir a la lista de permitidos"],
        liveBanDurationInvalid: ["封禁时长须大于 0 分钟。", "封鎖時間須大於 0 分鐘。", "Ban duration must be greater than 0 minutes.", "La durée du blocage doit dépasser 0 minute.", "ブロック時間は 0 分より長くしてください。", "차단 시간은 0분보다 커야 합니다.", "La durata del blocco deve essere superiore a 0 minuti.", "La duración del bloqueo debe ser superior a 0 minutos."],
        liveConnecting: ["正在连接", "正在連線", "Connecting", "Connexion en cours", "接続中", "연결 중", "Connessione in corso", "Conectando"],
        liveConnectionsEmpty: ["当前没有访客连接。", "目前沒有訪客連線。", "No visitor connections.", "Aucune connexion de visiteur.", "現在、接続中のクライアントはありません。", "현재 방문자 연결이 없습니다.", "Nessuna connessione in ingresso.", "No hay conexiones de visitantes."],
        liveConnectionsLabel: ["查看 {name} 的访客连接，当前 {count} 个", "查看 {name} 的訪客連線，目前有 {count} 個", "View visitor connections for {name} ({count} active)", "Voir les connexions de {name} ({count} actives)", "{name} のクライアント接続を表示（接続中 {count} 件）", "{name}의 방문자 연결 보기(활성 {count}개)", "Mostra le connessioni di {name} ({count} attive)", "Ver las conexiones de {name} ({count} activas)"],
        liveConnectionsLoading: ["正在读取访客连接…", "正在讀取訪客連線…", "Loading visitor connections…", "Chargement des connexions de visiteurs…", "クライアント接続を読み込み中…", "방문자 연결을 불러오는 중…", "Caricamento delle connessioni in ingresso…", "Cargando las conexiones de visitantes…"],
        liveConnectionsRetry: ["访客连接更新失败，页面会自动重试。", "訪客連線更新失敗，頁面會自動重試。", "Could not refresh visitor connections. Retrying automatically.", "Impossible d’actualiser les connexions de visiteurs. Nouvel essai automatique.", "クライアント接続を更新できませんでした。自動で再試行します。", "방문자 연결을 갱신하지 못했습니다. 자동으로 다시 시도합니다.", "Impossibile aggiornare le connessioni in ingresso. Il tentativo verrà ripetuto.", "No se pudieron actualizar las conexiones de visitantes. Se volverá a intentar automáticamente."],
        liveConnectionTotals: ["活动 {active} · 累计接纳 {accepted} · 累计拒绝 {rejected}", "使用中 {active} · 累計接受 {accepted} · 累計拒絕 {rejected}", "Active {active} · Accepted {accepted} · Rejected {rejected}", "Actives {active} · Acceptées {accepted} · Refusées {rejected}", "接続中 {active} · 許可 {accepted} · 拒否 {rejected}", "활성 {active} · 수락 누계 {accepted} · 거부 누계 {rejected}", "Attive {active} · Accettate {accepted} · Rifiutate {rejected}", "Activas {active} · Aceptadas {accepted} · Rechazadas {rejected}"],
        liveDeleteConfirmation: ["确定要删除“{name}”吗？关联的监听和连接会停止。", "確定要刪除「{name}」嗎？相關的監聽和連線將會停止。", "Delete “{name}”? Its listener and connections will stop.", "Supprimer « {name} » ? L’écoute et les connexions associées seront arrêtées.", "「{name}」を削除しますか？関連する待ち受けと接続が停止します。", "‘{name}’ 규칙을 삭제하시겠습니까? 관련 수신과 연결이 중지됩니다.", "Eliminare «{name}»? L’ascolto e le connessioni associate saranno interrotti.", "¿Eliminar «{name}»? Se detendrán la escucha y las conexiones asociadas."],
        liveDeleteRule: ["删除规则", "刪除規則", "Delete rule", "Supprimer la règle", "ルールを削除", "규칙 삭제", "Elimina regola", "Eliminar regla"],
        liveDisabled: ["已停用", "已停用", "Disabled", "Désactivée", "無効", "비활성", "Disattivata", "Desactivada"],
        liveDisableRule: ["停用规则", "停用規則", "Disable rule", "Désactiver la règle", "ルールを無効にする", "규칙 비활성화", "Disattiva regola", "Desactivar regla"],
        liveDiscardDraft: ["加载成功后将舍弃当前未保存的改动。", "載入成功後將捨棄目前未儲存的變更。", "Loading the latest settings will discard unsaved changes.", "Le chargement des derniers paramètres effacera les modifications non enregistrées.", "最新の設定を読み込むと、保存していない変更が破棄されます。", "최신 설정을 불러오면 저장하지 않은 변경 사항이 삭제됩니다.", "Caricando le impostazioni più recenti perderai le modifiche non salvate.", "Al cargar la configuración más reciente se descartarán los cambios sin guardar."],
        liveDisconnected: ["未连接", "未連線", "Disconnected", "Déconnecté", "未接続", "연결 끊김", "Disconnesso", "Sin conexión"],
        liveEditRule: ["编辑规则", "編輯規則", "Edit rule", "Modifier la règle", "ルールを編集", "규칙 편집", "Modifica regola", "Editar regla"],
        liveEnableRule: ["启用规则", "啟用規則", "Enable rule", "Activer la règle", "ルールを有効にする", "규칙 활성화", "Attiva regola", "Activar regla"],
        liveExpired: ["登录已失效", "登入已失效", "Session expired", "Session expirée", "セッション切れ", "세션 만료", "Sessione scaduta", "Sesión caducada"],
        liveGlobalSaved: ["全局设置已保存。", "全域設定已儲存。", "Global settings saved.", "Paramètres globaux enregistrés.", "全体設定を保存しました。", "전역 설정이 저장되었습니다.", "Impostazioni globali salvate.", "Configuración global guardada."],
        liveInputInvalid: ["请输入有效内容。", "請輸入有效內容。", "Enter a valid value.", "Saisissez une valeur valide.", "有効な値を入力してください。", "유효한 값을 입력하세요.", "Inserisci un valore valido.", "Introduce un valor válido."],
        liveInvalidConnections: ["服务返回的访客数据无效。", "服務傳回的訪客資料無效。", "The service returned invalid visitor data.", "Le service a renvoyé des données de visiteurs non valides.", "サービスから無効なクライアント接続データが返されました。", "서비스가 잘못된 방문자 데이터를 반환했습니다.", "Il servizio ha restituito dati di connessione non validi.", "El servicio devolvió datos de visitantes no válidos."],
        liveInvalidProbe: ["服务返回的检测结果无效，请重试。", "服務傳回的檢測結果無效，請重試。", "The service returned invalid test results. Try again.", "Le service a renvoyé des résultats non valides. Réessayez.", "サービスから無効なテスト結果が返されました。もう一度お試しください。", "서비스가 잘못된 테스트 결과를 반환했습니다. 다시 시도하세요.", "Il servizio ha restituito risultati non validi. Riprova.", "El servicio devolvió resultados no válidos. Vuelve a intentarlo."],
        liveInvalidSession: ["服务返回的登录会话无效。", "服務傳回的登入工作階段無效。", "The service returned an invalid session.", "Le service a renvoyé une session non valide.", "サービスから無効なセッションが返されました。", "서비스가 잘못된 로그인 세션을 반환했습니다.", "Il servizio ha restituito una sessione non valida.", "El servicio devolvió una sesión no válida."],
        liveInvalidSettings: ["服务返回的配置格式无效。", "服務傳回的設定格式無效。", "The service returned invalid settings.", "Le service a renvoyé des paramètres non valides.", "サービスから無効な設定データが返されました。", "서비스가 잘못된 설정을 반환했습니다.", "Il servizio ha restituito impostazioni non valide.", "El servicio devolvió una configuración no válida."],
        liveInvalidTraffic: ["服务返回的流量数据无效。", "服務傳回的流量資料無效。", "The service returned invalid traffic data.", "Le service a renvoyé des données de trafic non valides.", "サービスから無効な転送量データが返されました。", "서비스가 잘못된 트래픽 데이터를 반환했습니다.", "Il servizio ha restituito dati di traffico non validi.", "El servicio devolvió datos de tráfico no válidos."],
        liveListenFailed: ["监听失败", "監聽失敗", "Listener failed", "Écoute en échec", "待ち受けエラー", "수신 실패", "Errore di ascolto", "Error de escucha"],
        liveListening: ["监听中", "監聽中", "Listening", "En écoute", "待ち受け中", "수신 대기 중", "In ascolto", "En escucha"],
        liveLoadLatest: ["加载最新配置", "載入最新設定", "Load latest settings", "Charger les derniers paramètres", "最新の設定を読み込む", "최신 설정 불러오기", "Carica le impostazioni più recenti", "Cargar la configuración más reciente"],
        liveLoginRateLimit: ["登录尝试次数过多，请稍后重试。", "登入嘗試次數過多，請稍後重試。", "Too many login attempts. Try again later.", "Trop de tentatives de connexion. Réessayez plus tard.", "ログイン試行回数が上限に達しました。しばらくしてからお試しください。", "로그인 시도 횟수가 너무 많습니다. 나중에 다시 시도하세요.", "Troppi tentativi di accesso. Riprova più tardi.", "Demasiados intentos de inicio de sesión. Vuelve a intentarlo más tarde."],
        liveLogout: ["退出登录", "登出", "Sign out", "Se déconnecter", "ログアウト", "로그아웃", "Esci", "Cerrar sesión"],
        liveLogoutFailed: ["退出登录失败。{detail}", "登出失敗。{detail}", "Could not sign out. {detail}", "Impossible de se déconnecter. {detail}", "ログアウトできませんでした。{detail}", "로그아웃하지 못했습니다. {detail}", "Impossibile uscire. {detail}", "No se pudo cerrar la sesión. {detail}"],
        liveNetworkError: ["无法连接管理服务，请检查连接后重试。", "無法連線至管理服務，請檢查連線後重試。", "Could not reach the service. Check the connection and try again.", "Impossible de joindre le service. Vérifiez la connexion et réessayez.", "管理サービスに接続できませんでした。接続を確認してからお試しください。", "관리 서비스에 연결할 수 없습니다. 연결 상태를 확인한 후 다시 시도하세요.", "Impossibile raggiungere il servizio. Controlla la connessione e riprova.", "No se pudo conectar con el servicio. Comprueba la conexión y vuelve a intentarlo."],
        liveNewRule: ["新建规则", "新增規則", "New rule", "Nouvelle règle", "新しいルール", "새 규칙", "Nuova regola", "Nueva regla"],
        liveOnline: ["服务运行中", "服務運作中", "Service running", "Service en cours d’exécution", "サービス稼働中", "서비스 실행 중", "Servizio in esecuzione", "Servicio en funcionamiento"],
        livePendingLookup: ["API 访问接口 {endpoint} 已保存，重启 PortMapService 后生效。", "API 存取介面 {endpoint} 已儲存，重新啟動 PortMapService 後生效。", "API access endpoint {endpoint} saved. Restart PortMapService to apply it.", "Le point d’accès à l’API {endpoint} a été enregistré. Redémarrez PortMapService pour l’appliquer.", "API アクセスエンドポイント {endpoint} を保存しました。適用するには PortMapService を再起動してください。", "API 접속 엔드포인트 {endpoint}을(를) 저장했습니다. 적용하려면 PortMapService를 다시 시작하세요.", "Endpoint di accesso all’API {endpoint} salvato. Riavvia PortMapService per applicarlo.", "Se guardó el punto de acceso a la API {endpoint}. Reinicia PortMapService para aplicarlo."],
        liveProbeBusy: ["已有目标端口验证正在进行，请稍后重试。", "已有目標連接埠驗證正在進行，請稍後重試。", "A target port test is already running. Try again later.", "Un test des ports cibles est déjà en cours. Réessayez plus tard.", "ターゲットポートをすでにテスト中です。しばらくしてからお試しください。", "대상 포트를 이미 테스트 중입니다. 나중에 다시 시도하세요.", "È già in corso un test delle porte di destinazione. Riprova più tardi.", "Ya hay una prueba de puertos de destino en curso. Vuelve a intentarlo más tarde."],
        liveProbeBatchTimeout: ["管理后台未及时收到本批检测结果，可以重新验证。", "管理後台未及時收到本批檢測結果，可以重新驗證。", "The admin page did not receive the test results in time. Run the test again.", "La page d’administration n’a pas reçu les résultats à temps. Relancez le test.", "管理画面が時間内にテスト結果を受信できませんでした。再度テストしてください。", "관리 화면이 제시간에 테스트 결과를 받지 못했습니다. 다시 테스트하세요.", "La pagina di amministrazione non ha ricevuto i risultati in tempo. Ripeti il test.", "La página de administración no recibió los resultados a tiempo. Repite la prueba."],
        liveProbeComplete: ["已验证 {total} 个目标端口。", "已驗證 {total} 個目標連接埠。", "Target ports tested: {total}.", "Ports cibles testés : {total}.", "{total} 件のターゲットポートをテストしました。", "테스트한 대상 포트: {total}개.", "Porte di destinazione verificate: {total}.", "Puertos de destino comprobados: {total}."],
        liveProbeElapsed: ["耗时 {elapsed} 毫秒", "耗時 {elapsed} 毫秒", "Elapsed time: {elapsed} ms", "Temps écoulé : {elapsed} ms", "所要時間 {elapsed} ミリ秒", "소요 시간 {elapsed}ms", "Tempo trascorso: {elapsed} ms", "Tiempo transcurrido: {elapsed} ms"],
        liveProbeFailed: ["检测失败", "檢測失敗", "Test failed", "Échec du test", "テスト失敗", "테스트 실패", "Test non riuscito", "Error en la prueba"],
        liveProbePreparing: ["正在准备验证…", "正在準備驗證…", "Preparing port tests…", "Préparation des tests de ports…", "ポートテストを準備中…", "포트 테스트를 준비하는 중…", "Preparazione dei test delle porte…", "Preparando la prueba de puertos…"],
        liveProbeProgress: ["正在验证 {current} / {total} 个目标端口…", "正在驗證 {current} / {total} 個目標連接埠…", "Testing target ports: {current} / {total}…", "Test des ports cibles : {current} / {total}…", "ターゲットポートをテスト中（{current} / {total}）…", "대상 포트 테스트 중: {current} / {total}…", "Verifica delle porte di destinazione: {current} / {total}…", "Comprobando los puertos de destino: {current} / {total}…"],
        liveProbeStale: ["配置已更新，请重新验证目标端口。", "設定已更新，請重新驗證目標連接埠。", "Settings changed. Run the target port test again.", "Les paramètres ont changé. Relancez le test des ports cibles.", "設定が変更されました。ターゲットポートを再テストしてください。", "설정이 변경되었습니다. 대상 포트를 다시 테스트하세요.", "Le impostazioni sono cambiate. Ripeti il test delle porte di destinazione.", "La configuración cambió. Vuelve a comprobar los puertos de destino."],
        liveProbeStopped: ["目标端口验证已停止。", "目標連接埠驗證已停止。", "The target port test was stopped.", "Le test des ports cibles a été arrêté.", "ターゲットポートのテストを中止しました。", "대상 포트 테스트를 중지했습니다.", "Il test delle porte di destinazione è stato interrotto.", "Se detuvo la prueba de los puertos de destino."],
        liveProbeStoppedForSettings: ["配置已更新，本次验证已停止。可以重新验证目标端口。", "設定已更新，本次驗證已停止。可以重新驗證目標連接埠。", "The test stopped because settings changed. You can test the target ports again.", "Le test a été arrêté car les paramètres ont changé. Vous pouvez le relancer.", "設定が変更されたため、テストを中止しました。ターゲットポートを再テストできます。", "설정이 변경되어 테스트를 중지했습니다. 대상 포트를 다시 테스트할 수 있습니다.", "Il test è stato interrotto perché le impostazioni sono cambiate. Puoi ripeterlo.", "La prueba se detuvo porque cambió la configuración. Puedes volver a comprobar los puertos."],
        liveProbeTimeout: ["超时，未确认", "逾時，未確認", "Timed out, unconfirmed", "Délai dépassé, non confirmé", "タイムアウト、未確認", "시간 초과, 미확인", "Tempo scaduto, non confermato", "Tiempo agotado, sin confirmar"],
        liveProbeConnectedDetail: ["已连接 {endpoint}", "已連線至 {endpoint}", "Connected to {endpoint}", "Connexion à {endpoint} établie", "{endpoint} に接続しました", "{endpoint}에 연결됨", "Connessione a {endpoint} riuscita", "Conexión establecida con {endpoint}"],
        liveProbeDeadlineDetail: ["{seconds} 秒内未建立 TCP 连接，可达性尚未确认。", "{seconds} 秒內未建立 TCP 連線，可達性尚未確認。", "No TCP connection was established within {seconds} s. Reachability is unconfirmed.", "Aucune connexion TCP établie en {seconds} s. L’accessibilité reste à confirmer.", "{seconds} 秒以内に TCP 接続が確立しませんでした。到達可能かどうかは未確認です。", "{seconds}초 내에 TCP 연결이 설정되지 않아 접근 가능 여부를 확인하지 못했습니다.", "Nessuna connessione TCP stabilita entro {seconds} s. Raggiungibilità da confermare.", "No se estableció una conexión TCP en {seconds} s. La accesibilidad queda sin confirmar."],
        liveProbeSocketTimeoutDetail: ["系统报告连接超时，可达性尚未确认。", "系統回報連線逾時，可達性尚未確認。", "The system reported a connection timeout. Reachability is unconfirmed.", "Le système a signalé un délai de connexion dépassé. L’accessibilité reste à confirmer.", "システムで接続がタイムアウトしました。到達可能かどうかは未確認です。", "시스템에서 연결 시간 초과를 보고했습니다. 접근 가능 여부를 확인하지 못했습니다.", "Il sistema ha segnalato il timeout della connessione. Raggiungibilità da confermare.", "El sistema indicó un tiempo de conexión agotado. La accesibilidad queda sin confirmar."],
        liveProbeDnsDetail: ["未能解析目标域名。", "無法解析目標網域名稱。", "The target hostname could not be resolved.", "Impossible de résoudre le nom d’hôte cible.", "ターゲットのホスト名を解決できませんでした。", "대상 호스트 이름을 확인할 수 없습니다.", "Impossibile risolvere il nome host di destinazione.", "No se pudo resolver el nombre de host de destino."],
        liveProbeRefusedDetail: ["目标拒绝了 TCP 连接。", "目標拒絕了 TCP 連線。", "The target refused the TCP connection.", "La cible a refusé la connexion TCP.", "ターゲットが TCP 接続を拒否しました。", "대상이 TCP 연결을 거부했습니다.", "La destinazione ha rifiutato la connessione TCP.", "El destino rechazó la conexión TCP."],
        liveProbeNoRouteDetail: ["系统无法到达目标地址。", "系統無法到達目標位址。", "The system could not reach the target address.", "Le système n’a pas pu atteindre l’adresse cible.", "システムからターゲットアドレスに到達できませんでした。", "시스템에서 대상 주소에 접근할 수 없습니다.", "Il sistema non è riuscito a raggiungere l’indirizzo di destinazione.", "El sistema no pudo llegar a la dirección de destino."],
        liveProbeInvalidTargetDetail: ["目标主机或端口配置无效。", "目標主機或連接埠設定無效。", "The target host or port is invalid.", "L’hôte ou le port cible n’est pas valide.", "ターゲットのホストまたはポートが無効です。", "대상 호스트 또는 포트가 유효하지 않습니다.", "L’host o la porta di destinazione non è valido.", "El host o el puerto de destino no es válido."],
        liveProbeOtherDetail: ["TCP 连接检测失败。", "TCP 連線檢測失敗。", "The TCP connection test failed.", "Le test de connexion TCP a échoué.", "TCP 接続テストに失敗しました。", "TCP 연결 테스트에 실패했습니다.", "Il test di connessione TCP non è riuscito.", "Falló la prueba de conexión TCP."],
        liveProbeResultDetail: ["{detail} · {elapsed}", "{detail} · {elapsed}", "{detail} · {elapsed}", "{detail} · {elapsed}", "{detail} · {elapsed}", "{detail} · {elapsed}", "{detail} · {elapsed}", "{detail} · {elapsed}"],
        liveReachable: ["可达", "可連線", "Reachable", "Accessible", "到達可能", "연결 가능", "Raggiungibile", "Accesible"],
        liveRefreshBeforeProbeFailed: ["无法刷新当前配置，请重试。", "無法重新整理目前設定，請重試。", "Could not refresh current settings. Try again.", "Impossible d’actualiser les paramètres. Réessayez.", "現在の設定を更新できませんでした。もう一度お試しください。", "현재 설정을 갱신하지 못했습니다. 다시 시도하세요.", "Impossibile aggiornare le impostazioni attuali. Riprova.", "No se pudo actualizar la configuración actual. Vuelve a intentarlo."],
        liveReloadDraftFailed: ["加载失败，当前草稿已保留。{detail}", "載入失敗，目前的草稿已保留。{detail}", "Could not load settings. Your draft was kept. {detail}", "Impossible de charger les paramètres. Le brouillon est conservé. {detail}", "設定を読み込めませんでした。編集中の内容は保持されています。{detail}", "설정을 불러오지 못했습니다. 초안을 유지했습니다. {detail}", "Impossibile caricare le impostazioni. La bozza è stata conservata. {detail}", "No se pudo cargar la configuración. Se conservó el borrador. {detail}"],
        liveRequestTimeout: ["请求超时。请刷新状态后重试。", "請求逾時。請重新整理狀態後重試。", "The request timed out. Refresh the status and try again.", "La requête a expiré. Actualisez l’état et réessayez.", "リクエストがタイムアウトしました。状態を更新して再試行してください。", "요청 시간이 초과되었습니다. 상태를 갱신한 후 다시 시도하세요.", "La richiesta è scaduta. Aggiorna lo stato e riprova.", "La solicitud agotó el tiempo de espera. Actualiza el estado y vuelve a intentarlo."],
        liveRevisionChanged: ["配置已在其他操作中更新。保存前请加载最新配置。", "設定已在其他操作中更新。儲存前請載入最新設定。", "Settings changed in another operation. Load the latest settings before saving.", "Les paramètres ont changé lors d’une autre opération. Chargez la dernière version avant d’enregistrer.", "別の操作で設定が更新されました。保存する前に最新の設定を読み込んでください。", "다른 작업에서 설정이 변경되었습니다. 저장하기 전에 최신 설정을 불러오세요.", "Le impostazioni sono cambiate durante un’altra operazione. Carica l’ultima versione prima di salvare.", "La configuración cambió en otra operación. Carga la versión más reciente antes de guardar."],
        liveRuleAction: ["{action} {name}", "{action} {name}", "{action} {name}", "{action} {name}", "{name}を{action}", "{name} {action}", "{action} {name}", "{action} {name}"],
        liveRuleCreated: ["规则已创建。", "規則已建立。", "Rule created.", "Règle créée.", "ルールを作成しました。", "규칙이 생성되었습니다.", "Regola creata.", "Regla creada."],
        liveRuleDeleted: ["规则已删除。", "規則已刪除。", "Rule deleted.", "Règle supprimée.", "ルールを削除しました。", "규칙이 삭제되었습니다.", "Regola eliminata.", "Regla eliminada."],
        liveRuleDisabled: ["规则已停用。", "規則已停用。", "Rule disabled.", "Règle désactivée.", "ルールを無効にしました。", "규칙이 비활성화되었습니다.", "Regola disattivata.", "Regla desactivada."],
        liveRuleEnabled: ["规则已启用。", "規則已啟用。", "Rule enabled.", "Règle activée.", "ルールを有効にしました。", "규칙이 활성화되었습니다.", "Regola attivata.", "Regla activada."],
        liveRuleRemoved: ["此规则已移除。", "此規則已移除。", "This rule has been removed.", "Cette règle a été supprimée.", "このルールは削除されました。", "이 규칙은 삭제되었습니다.", "Questa regola è stata rimossa.", "Esta regla se ha eliminado."],
        liveRuleUpdated: ["规则已更新。", "規則已更新。", "Rule updated.", "Règle mise à jour.", "ルールを更新しました。", "규칙이 업데이트되었습니다.", "Regola aggiornata.", "Regla actualizada."],
        liveSaveGlobal: ["保存全局设置", "儲存全域設定", "Save global settings", "Enregistrer les paramètres globaux", "全体設定を保存", "전역 설정 저장", "Salva impostazioni globali", "Guardar configuración global"],
        liveSaveRule: ["保存规则", "儲存規則", "Save rule", "Enregistrer la règle", "ルールを保存", "규칙 저장", "Salva regola", "Guardar regla"],
        liveSecondaryInvalid: ["二级密码验证失败。{detail}", "二級密碼驗證失敗。{detail}", "Secondary password verification failed. {detail}", "Échec de la vérification du mot de passe secondaire. {detail}", "二次パスワードを確認できませんでした。{detail}", "보조 비밀번호 인증에 실패했습니다. {detail}", "Verifica della password secondaria non riuscita. {detail}", "No se pudo validar la contraseña secundaria. {detail}"],
        liveSecondaryPrompt: ["输入二级密码后确认{action}。", "輸入二級密碼以確認{action}。", "Enter the secondary password to confirm: {action}.", "Saisissez le mot de passe secondaire pour confirmer : {action}.", "「{action}」を確定するには、二次パスワードを入力してください。", "‘{action}’ 작업을 확인하려면 보조 비밀번호를 입력하세요.", "Inserisci la password secondaria per confermare: {action}.", "Introduce la contraseña secundaria para confirmar: {action}."],
        liveSecondaryRateLimit: ["二级密码尝试次数过多，请稍后重试。", "二級密碼嘗試次數過多，請稍後重試。", "Too many secondary password attempts. Try again later.", "Trop de tentatives de mot de passe secondaire. Réessayez plus tard.", "二次パスワードの試行回数が上限に達しました。しばらくしてからお試しください。", "보조 비밀번호 시도 횟수가 너무 많습니다. 나중에 다시 시도하세요.", "Troppi tentativi di password secondaria. Riprova più tardi.", "Demasiados intentos con la contraseña secundaria. Vuelve a intentarlo más tarde."],
        liveSessionExpired: ["登录已失效，请重新登录。", "登入已失效，請重新登入。", "Your session expired. Sign in again.", "Votre session a expiré. Reconnectez-vous.", "セッションが切れました。もう一度ログインしてください。", "세션이 만료되었습니다. 다시 로그인하세요.", "La sessione è scaduta. Accedi di nuovo.", "Tu sesión caducó. Vuelve a iniciar sesión."],
        liveSignedOut: ["未登录", "未登入", "Signed out", "Non connecté", "未ログイン", "로그인되지 않음", "Accesso non effettuato", "Sin iniciar sesión"],
        liveSignInAgain: ["重新登录", "重新登入", "Sign in again", "Se reconnecter", "再ログイン", "다시 로그인", "Accedi di nuovo", "Volver a iniciar sesión"],
        liveStatusRefreshFailed: ["状态更新失败", "狀態更新失敗", "Status update failed", "Échec de l’actualisation de l’état", "状態を更新できません", "상태 갱신 실패", "Aggiornamento dello stato non riuscito", "Error al actualizar el estado"],
        liveTrafficRetry: ["实时流量更新失败，页面会自动重试。", "即時流量更新失敗，頁面會自動重試。", "Could not refresh live traffic. Retrying automatically.", "Impossible d’actualiser le trafic en direct. Nouvel essai automatique.", "リアルタイムの転送量を更新できませんでした。自動で再試行します。", "실시간 트래픽을 갱신하지 못했습니다. 자동으로 다시 시도합니다.", "Impossibile aggiornare il traffico in tempo reale. Il tentativo verrà ripetuto.", "No se pudo actualizar el tráfico en tiempo real. Se volverá a intentar automáticamente."],
        liveUnexpectedError: ["操作失败，请重试。", "操作失敗，請重試。", "Something went wrong. Try again.", "L’opération a échoué. Réessayez.", "操作に失敗しました。もう一度お試しください。", "작업에 실패했습니다. 다시 시도하세요.", "L’operazione non è riuscita. Riprova.", "La operación falló. Vuelve a intentarlo."],
        liveUnnamedRule: ["未命名规则", "未命名規則", "Unnamed rule", "Règle sans nom", "名前のないルール", "이름 없는 규칙", "Regola senza nome", "Regla sin nombre"],
        liveUnreachable: ["不可达", "無法連線", "Unreachable", "Inaccessible", "到達不可", "연결 불가", "Non raggiungibile", "Inaccesible"],
        liveUntested: ["未检测", "尚未檢測", "Not tested", "Non testé", "未テスト", "테스트하지 않음", "Non verificata", "Sin comprobar"],
        liveViewConnections: ["查看访客连接", "查看訪客連線", "View visitor connections", "Voir les connexions de visiteurs", "クライアント接続を表示", "방문자 연결 보기", "Mostra le connessioni in ingresso", "Ver las conexiones de visitantes"],
        liveVisitorAllowed: ["已将 {ip} 加入全局白名单。", "已將 {ip} 加入全域允許清單。", "Added {ip} to the global allowlist.", "{ip} a été ajouté aux autorisations globales.", "{ip} を全体の許可リストに追加しました。", "{ip}을(를) 전역 허용 목록에 추가했습니다.", "{ip} è stato aggiunto alle autorizzazioni globali.", "Se añadió {ip} a la lista global de permitidos."],
        liveVisitorAlreadyAllowed: ["已在白名单", "已在允許清單", "Already allowed", "Déjà autorisée", "許可済み", "이미 허용됨", "Già autorizzato", "Ya permitido"],
        liveWaitingStatus: ["等待状态", "等待狀態", "Awaiting status", "En attente de l’état", "状態を取得中", "상태 대기 중", "In attesa dello stato", "Esperando el estado"],
        liveWrongPassword: ["登录密码不正确。", "登入密碼不正確。", "Incorrect login password.", "Mot de passe de connexion incorrect.", "ログインパスワードが正しくありません。", "로그인 비밀번호가 올바르지 않습니다.", "Password di accesso errata.", "Contraseña de inicio de sesión incorrecta."]
    };

    const bindings = new WeakMap();
    const attributes = [
        ["data-i18n", "textContent"],
        ["data-i18n-title", "title"],
        ["data-i18n-placeholder", "placeholder"],
        ["data-i18n-aria-label", "aria-label"]
    ];
    const selector = [...attributes.map(([name]) => `[${name}]`), "[data-i18n-live]"].join(", ");
    const picker = document.getElementById("language");
    let locale = defaultLanguage;
    let integers;
    let decimals;
    let percentages;

    function number(value, decimal = false) {
        return (decimal ? decimals : integers).format(value);
    }

    function percent(value) {
        return percentages.format(value / 100);
    }

    function t(key, values) {
        const dynamic = Object.hasOwn(dynamicMessages, key) ? dynamicMessages[key] : undefined;
        const template = dynamic?.[languages.indexOf(locale)]
            ?? globalThis.portMapUiMessages?.[locale]?.[key]
            ?? globalThis.portMapErrorMessages?.[locale]?.[key]
            ?? globalThis.portMapUiMessages?.[defaultLanguage]?.[key]
            ?? globalThis.portMapErrorMessages?.[defaultLanguage]?.[key];
        if (typeof template !== "string") return "";
        return template.replace(/\{(\w+)\}/g, (_, name) => resolve(values?.[name])).trim();
    }

    function resolve(value) {
        if (Array.isArray(value)) return t(value[0], value[1]);
        if (typeof value === "number") return number(value);
        if (typeof value === "function") return resolve(value());
        return value == null ? "" : String(value);
    }

    function write(element, attribute, text) {
        if (attribute === "textContent") {
            if (element.textContent !== text) element.textContent = text;
        } else if (attribute === "validity") {
            element.setCustomValidity(text);
        } else if (element.getAttribute(attribute) !== text) {
            element.setAttribute(attribute, text);
        }
    }

    function set(element, value, attribute = "textContent") {
        let values = bindings.get(element);
        if (value == null || value === "") {
            values?.delete(attribute);
            if (!values?.size) {
                bindings.delete(element);
                if (element.hasAttribute("data-i18n-live")) element.removeAttribute("data-i18n-live");
            }
        } else {
            if (!values) {
                values = new Map();
                bindings.set(element, values);
                element.setAttribute("data-i18n-live", "");
            }
            values.set(attribute, value);
        }
        write(element, attribute, resolve(value));
    }

    function apply(root = document) {
        function update(element) {
            const values = bindings.get(element);
            for (const [marker, attribute] of attributes) {
                const key = element.getAttribute(marker);
                if (!key || values?.has(attribute)) continue;
                const text = t(key);
                if (text) write(element, attribute, text);
            }
            if (values) {
                for (const [attribute, value] of values) write(element, attribute, resolve(value));
            }
        }
        if (root.matches?.(selector)) update(root);
        root.querySelectorAll(selector).forEach(update);
    }

    function selectLanguage(language) {
        locale = languages.includes(language) ? language : defaultLanguage;
        integers = new Intl.NumberFormat(locale);
        decimals = new Intl.NumberFormat(locale, { maximumFractionDigits: 1 });
        percentages = new Intl.NumberFormat(locale, { style: "percent", maximumFractionDigits: 1 });
        document.documentElement.lang = locale;
        if (picker) picker.value = locale;
        apply();
    }

    let savedLanguage;
    try { savedLanguage = localStorage.getItem(storageKey); } catch { /* Language preference is optional. */ }
    selectLanguage(savedLanguage);
    picker?.addEventListener("change", () => {
        selectLanguage(picker.value);
        try { localStorage.setItem(storageKey, locale); } catch { /* The language still changes for this page. */ }
    });
    globalThis.portMapI18n = { t, set, apply, number, percent };
})();
