using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace KLAX {
 // English strings are stable UI keys only. Steam IDs, names, codes and wire
 // data never pass through the translation table.
 internal static class Ui {
    static readonly Dictionary<string,string[]> rows=new Dictionary<string,string[]> {
        {"en","KLAX Solo|KLAX Multiplayer|Full View|Multiplayer|Shared radar|Steam friends   /   1 host + 3 guests|Create room|Keys|Find code|Back|Join|Room code|Clear|Backspace|Done|Close|Copy|Approve|Ready|Waiting|Check version|Share this code with your Steam friends|Start now   /   Allow late joins|Start shift|Ready   /   Waiting for host|Waiting for approval|Leave|KLAX.cm1 missing. Extract the ZIP in the game folder.|Map load failed|Open a blank Level Editor first.|KLAX.cm1   /   Install the matching map beside the EXE.|Steam offline|Lobby unavailable|Check room code|Steam friends only|Check game, map and plugin versions|Join failed|Host or version changed|Room closed|Steam timeout|Steam error|Plugin|Map|You|Host|Different builds allowed|Build unavailable|Room version unavailable|Callsigns|Direct to exit|Climb first|Accepted|Busy|Declined|Expired|Paused|No reply|Select a flight|Takeoff|Landing|Waypoint|After takeoff|Return to a blank editor to rejoin.|Retry start notification".Split('|')},
        {"zh-Hans","KLAX 单人|KLAX 多人联机|全图|多人联机|共享雷达|Steam 好友   /   1 名房主 + 3 名玩家|创建房间|键盘|查找房间|返回|加入|房间码|清空|退格|完成|关闭|复制|批准|已就绪|等待中|检查版本|请将房间码发给 Steam 好友|立即开始，允许中途加入|开始执勤|已就绪，等待房主开始|等待房主批准|离开|缺少 KLAX.cm1，请将压缩包解压到游戏目录|地图加载失败|请先打开空白的关卡编辑器|请将配套的 KLAX.cm1 放在游戏程序旁|Steam 离线|房间不可用|请检查房间码|仅限 Steam 好友|请检查游戏、地图和插件版本|加入失败|房主或版本已更改|房间已关闭|Steam 连接超时|Steam 错误|插件|地图|你|房主|允许不同的游戏构建版本|无法获取构建版本|无法获取房间版本|航班呼号|直飞出口|请先爬升|已接受|忙碌|已拒绝|已过期|已暂停|无响应|请选择航班|起飞|着陆|航路点|起飞后|请返回空白关卡编辑器重新加入。|重发开始通知".Split('|')},
        {"zh-Hant","KLAX 單人|KLAX 多人連線|全圖|多人連線|共用雷達|Steam 好友   /   1 位房主 + 3 位玩家|建立房間|鍵盤|尋找房間|返回|加入|房間代碼|清除|退格|完成|關閉|複製|核准|已就緒|等待中|檢查版本|請將房間代碼傳給 Steam 好友|立即開始，允許中途加入|開始值班|已就緒，等待房主開始|等待房主核准|離開|缺少 KLAX.cm1，請將壓縮檔解壓縮至遊戲資料夾|地圖載入失敗|請先開啟空白的關卡編輯器|請將配套的 KLAX.cm1 放在遊戲執行檔旁|Steam 離線|房間無法使用|請檢查房間代碼|僅限 Steam 好友|請檢查遊戲、地圖和外掛版本|加入失敗|房主或版本已變更|房間已關閉|Steam 連線逾時|Steam 錯誤|外掛|地圖|你|房主|允許不同的遊戲組建版本|無法取得組建版本|無法取得房間版本|航班呼號|直飛出口|請先爬升|已接受|忙碌|已拒絕|已逾期|已暫停|無回應|請選擇航班|起飛|降落|航路點|起飛後|請返回空白關卡編輯器重新加入。|重新傳送開始通知".Split('|')},
        {"ja","KLAX ソロ|KLAX マルチ|全域表示|マルチプレイ|共有レーダー|Steam フレンド   /   ホスト 1 人 + ゲスト 3 人|ルーム作成|キー|コード検索|戻る|参加|ルームコード|クリア|一字削除|完了|閉じる|コピー|承認|準備完了|待機中|バージョン確認|このコードを Steam フレンドに送信してください|今すぐ開始（途中参加可）|管制開始|準備完了   /   ホスト待ち|承認待ち|退出|KLAX.cm1 がありません。ゲームフォルダーに展開してください|マップの読み込みに失敗しました|先に空のレベルエディターを開いてください|対応する KLAX.cm1 をゲームの実行ファイルと同じ場所に置いてください|Steam がオフラインです|ルームを利用できません|ルームコードを確認してください|Steam フレンド限定|ゲーム、マップ、プラグインのバージョンを確認してください|参加できませんでした|ホストまたはバージョンが変更されました|ルームは閉じられました|Steam タイムアウト|Steam エラー|プラグイン|マップ|自分|ホスト|ビルドが異なっても参加できます|ビルド情報なし|ルームのバージョン不明|コールサイン|出口へ直行|先に上昇してください|受理|操作中|拒否|期限切れ|一時停止|応答なし|便を選択|離陸|着陸|ウェイポイント|離陸後|空のエディターに戻って再参加してください。|開始通知を再送".Split('|')},
        {"ko","KLAX 싱글|KLAX 멀티|전체 보기|멀티플레이|공유 레이더|Steam 친구   /   방장 1명 + 참가자 3명|방 만들기|키패드|코드 검색|뒤로|참가|방 코드|지우기|한 글자 삭제|완료|닫기|복사|승인|준비 완료|대기 중|버전 확인|이 코드를 Steam 친구에게 보내세요|지금 시작   /   중도 참가 허용|관제 시작|준비 완료   /   방장 대기 중|승인 대기 중|나가기|KLAX.cm1이 없습니다. 게임 폴더에 압축을 푸세요|맵 로드 실패|먼저 빈 레벨 편집기를 여세요|게임 실행 파일 옆에 올바른 KLAX.cm1을 넣으세요|Steam 오프라인|방을 사용할 수 없습니다|방 코드를 확인하세요|Steam 친구만 가능|게임, 맵, 플러그인 버전을 확인하세요|참가 실패|방장 또는 버전이 변경되었습니다|방이 닫혔습니다|Steam 시간 초과|Steam 오류|플러그인|지도|나|방장|빌드가 달라도 참여할 수 있습니다|빌드 정보 없음|방 버전 정보 없음|호출 부호|출구로 직행|먼저 상승하세요|수락됨|조작 중|거절됨|만료됨|일시 정지|응답 없음|항공편 선택|이륙|착륙|경유지|이륙 후|빈 편집기로 돌아가 다시 참가하세요.|시작 알림 다시 보내기".Split('|')},
        {"fr","KLAX Solo|KLAX Multi|Vue globale|Multijoueur|Radar partagé|Amis Steam   /   1 hôte + 3 invités|Créer un salon|Clavier|Rechercher|Retour|Rejoindre|Code du salon|Effacer|Retour arrière|Terminé|Fermer|Copier|Accepter|Prêt|En attente|Vérifier la version|Partagez ce code avec vos amis Steam|Démarrer et accepter les arrivées en cours de partie|Prendre le service|Prêt   /   En attente de l’hôte|En attente d’accord|Quitter|KLAX.cm1 absent. Décompressez le ZIP dans le dossier du jeu.|Échec du chargement de la carte|Ouvrez d’abord un éditeur de niveau vide.|Placez le bon fichier KLAX.cm1 à côté de l’exécutable.|Steam hors ligne|Salon indisponible|Vérifiez le code du salon|Amis Steam uniquement|Vérifiez les versions du jeu, de la carte et du module|Connexion impossible|L’hôte ou la version a changé|Salon fermé|Délai Steam dépassé|Erreur Steam|Extension|Carte|Vous|Hôte|Les builds différents sont autorisés|Build indisponible|Version du salon indisponible|Indicatifs|Direct vers la sortie|Montez d’abord|Accepté|Occupé|Refusé|Expiré|En pause|Sans réponse|Sélectionnez un vol|Décollage|Atterrissage|Point de route|Après décollage|Pour rejoindre à nouveau, ouvrez un éditeur vide.|Renvoyer le signal de départ".Split('|')},
        {"de","KLAX Solo|KLAX Mehrspieler|Gesamtansicht|Mehrspieler|Gemeinsames Radar|Steam-Freunde   /   1 Host + 3 Gäste|Raum erstellen|Tasten|Code suchen|Zurück|Beitreten|Raumcode|Leeren|Rücktaste|Fertig|Schließen|Kopieren|Zulassen|Bereit|Wartet|Version prüfen|Teile diesen Code mit deinen Steam-Freunden|Jetzt starten und späteren Beitritt erlauben|Schicht starten|Bereit   /   Warte auf Host|Warte auf Freigabe|Verlassen|KLAX.cm1 fehlt. Entpacke die ZIP-Datei im Spielordner.|Karte konnte nicht geladen werden|Öffne zuerst einen leeren Level-Editor.|Lege die passende KLAX.cm1 neben die EXE-Datei.|Steam offline|Raum nicht verfügbar|Raumcode prüfen|Nur Steam-Freunde|Versionen von Spiel, Karte und Plugin prüfen|Beitritt fehlgeschlagen|Host oder Version geändert|Raum geschlossen|Steam-Zeitüberschreitung|Steam-Fehler|Plugin|Karte|Du|Host|Verschiedene Builds sind erlaubt|Build nicht verfügbar|Raumversion nicht verfügbar|Rufzeichen|Direkt zum Ausflugpunkt|Zuerst steigen|Bestätigt|Belegt|Abgelehnt|Abgelaufen|Pausiert|Keine Antwort|Flug auswählen|Start|Landung|Wegpunkt|Nach dem Start|Öffne zum erneuten Beitritt einen leeren Editor.|Startsignal erneut senden".Split('|')},
        {"nl","KLAX Solo|KLAX Samen|Overzicht|Multiplayer|Gedeelde radar|Steam-vrienden   /   1 host + 3 gasten|Kamer maken|Toetsen|Code zoeken|Terug|Deelnemen|Kamercode|Wissen|Terugtoets|Klaar|Sluiten|Kopiëren|Toelaten|Klaar|Wacht|Versie nakijken|Deel deze code met je Steam-vrienden|Nu starten en later aansluiten toestaan|Dienst starten|Klaar   /   Wachten op de host|Wachten op goedkeuring|Verlaten|KLAX.cm1 ontbreekt. Pak de ZIP uit in de spelmap.|Kaart laden mislukt|Open eerst een lege leveleditor.|Plaats de juiste KLAX.cm1 naast het spelprogramma.|Steam offline|Kamer niet beschikbaar|Controleer de kamercode|Alleen Steam-vrienden|Controleer de versies van spel, kaart en plug-in|Deelnemen mislukt|Host of versie gewijzigd|Kamer gesloten|Time-out bij Steam|Steam-fout|Plugin|Kaart|Jij|Host|Verschillende builds zijn toegestaan|Build niet beschikbaar|Kamerversie niet beschikbaar|Roepnamen|Direct naar uitgang|Eerst stijgen|Aanvaard|Bezet|Geweigerd|Verlopen|Gepauzeerd|Geen reactie|Kies een vlucht|Opstijgen|Landing|Routepunt|Na vertrek|Open een lege editor om opnieuw deel te nemen.|Startsignaal opnieuw versturen".Split('|')},
        {"es","KLAX Solo|KLAX Multijugador|Vista total|Multijugador|Radar compartido|Amigos de Steam   /   1 anfitrión + 3 invitados|Crear sala|Teclado|Buscar código|Volver|Unirse|Código de sala|Limpiar|Retroceso|Listo|Cerrar|Copiar|Aceptar|Listo|En espera|Revisar versión|Comparte el código con tus amigos de Steam|Empezar y permitir incorporaciones posteriores|Iniciar turno|Listo   /   Esperando al anfitrión|Esperando aprobación|Salir|Falta KLAX.cm1. Extrae el ZIP en la carpeta del juego.|Error al cargar el mapa|Abre primero un editor de niveles vacío.|Pon el archivo KLAX.cm1 correcto junto al ejecutable.|Steam sin conexión|Sala no disponible|Revisa el código de sala|Solo amigos de Steam|Revisa las versiones del juego, el mapa y el complemento|No se pudo entrar|Cambió el anfitrión o la versión|Sala cerrada|Tiempo de espera de Steam agotado|Error de Steam|Plugin|Mapa|Tú|Anfitrión|Se permiten compilaciones distintas|Compilación no disponible|Versión de la sala no disponible|Indicativos|Directo a la salida|Asciende primero|Aceptado|Ocupado|Rechazado|Caducado|En pausa|Sin respuesta|Selecciona un vuelo|Despegue|Aterrizaje|Punto de ruta|Tras despegar|Vuelve a un editor vacío para unirte de nuevo.|Reenviar aviso de inicio".Split('|')},
        {"pt","KLAX Solo|KLAX Multijogador|Visão geral|Multijogador|Radar compartilhado|Amigos do Steam   /   1 anfitrião + 3 convidados|Criar sala|Teclado|Buscar código|Voltar|Entrar|Código da sala|Limpar|Apagar|Pronto|Fechar|Copiar|Aceitar|Pronto|Aguardando|Verificar versão|Compartilhe o código com seus amigos do Steam|Iniciar agora e permitir entradas durante a partida|Iniciar turno|Pronto   /   Aguardando o anfitrião|Aguardando aprovação|Sair|Falta KLAX.cm1. Extraia o ZIP na pasta do jogo.|Falha ao carregar o mapa|Abra primeiro um editor de fases vazio.|Coloque o KLAX.cm1 correto ao lado do executável.|Steam offline|Sala indisponível|Verifique o código da sala|Apenas amigos do Steam|Verifique as versões do jogo, do mapa e do plugin|Falha ao entrar|O anfitrião ou a versão mudou|Sala fechada|Tempo limite do Steam esgotado|Erro do Steam|Plugin|Mapa|Você|Anfitrião|São permitidas builds diferentes|Build indisponível|Versão da sala indisponível|Indicativos|Direto para a saída|Suba primeiro|Aceito|Ocupado|Recusado|Expirado|Em pausa|Sem resposta|Selecione um voo|Decolagem|Pouso|Ponto de rota|Após decolar|Volte a um editor vazio para entrar novamente.|Reenviar aviso de início".Split('|')},
        {"pl","KLAX Solo|KLAX Wspólnie|Cały obszar|Wielu graczy|Wspólny radar|Znajomi ze Steam   /   1 gospodarz + 3 gości|Utwórz pokój|Klawisze|Szukaj kodu|Wstecz|Dołącz|Kod pokoju|Wyczyść|Usuń znak|Gotowe|Zamknij|Kopiuj|Zatwierdź|Gotowy|Czeka|Sprawdź wersję|Udostępnij kod znajomym ze Steam|Zacznij teraz i zezwól na dołączanie w trakcie|Rozpocznij zmianę|Gotowy   /   Oczekiwanie na gospodarza|Oczekiwanie na zgodę|Opuść|Brak KLAX.cm1. Rozpakuj ZIP w folderze gry.|Nie udało się wczytać mapy|Najpierw otwórz pusty edytor poziomów.|Umieść właściwy KLAX.cm1 obok pliku EXE.|Steam offline|Pokój niedostępny|Sprawdź kod pokoju|Tylko znajomi ze Steam|Sprawdź wersje gry, mapy i wtyczki|Nie udało się dołączyć|Zmienił się gospodarz lub wersja|Pokój zamknięty|Upłynął limit czasu Steam|Błąd Steam|Wtyczka|Mapa|Ty|Gospodarz|Różne kompilacje są dozwolone|Brak numeru kompilacji|Brak wersji pokoju|Znaki wyw.|Prosto do wyjścia|Najpierw wznieś się|Przyjęto|Zajęty|Odrzucono|Wygasło|Pauza|Brak odpowiedzi|Wybierz lot|Start|Lądowanie|Punkt trasy|Po starcie|Wróć do pustego edytora, aby dołączyć ponownie.|Wyślij ponownie sygnał startu".Split('|')},
        {"ru","KLAX Соло|KLAX По сети|Весь сектор|По сети|Общий радар|Друзья в Steam   /   1 ведущий + 3 гостя|Создать комнату|Клавиши|Найти по коду|Назад|Войти|Код комнаты|Очистить|Стереть|Готово|Закрыть|Копировать|Принять|Готов|Ожидание|Проверьте версию|Отправьте код друзьям в Steam|Начать и разрешить вход во время игры|Начать смену|Готов   /   Ожидание ведущего|Ожидание одобрения|Выйти|Нет KLAX.cm1. Распакуйте ZIP в папку игры.|Ошибка загрузки карты|Сначала откройте пустой редактор уровней.|Поместите нужный KLAX.cm1 рядом с EXE-файлом.|Steam не в сети|Комната недоступна|Проверьте код комнаты|Только друзья в Steam|Проверьте версии игры, карты и плагина|Не удалось войти|Сменился ведущий или версия|Комната закрыта|Время ожидания Steam истекло|Ошибка Steam|Плагин|Карта|Вы|Хост|Разные сборки разрешены|Сборка неизвестна|Версия комнаты неизвестна|Позывные|Прямо к точке выхода|Сначала наберите высоту|Принято|Занято|Отказ|Время вышло|Пауза|Нет ответа|Выберите рейс|Взлёт|Посадка|Путевая точка|После взлёта|Чтобы войти снова, откройте пустой редактор.|Повторить сигнал о начале".Split('|')},
        {"uk","KLAX Соло|KLAX Онлайн|Увесь сектор|Мережева гра|Спільний радар|Друзі у Steam   /   1 ведучий + 3 гості|Створити кімнату|Клавіші|Знайти за кодом|Назад|Увійти|Код кімнати|Очистити|Стерти знак|Готово|Закрити|Копіювати|Схвалити|Готовий|Очікування|Перевірте версію|Надішліть цей код друзям у Steam|Почати й дозволити вхід під час гри|Почати зміну|Готовий   /   Очікування ведучого|Очікування схвалення|Вийти|Немає KLAX.cm1. Розпакуйте ZIP у папку гри.|Помилка завантаження мапи|Спочатку відкрийте порожній редактор рівнів.|Помістіть потрібний KLAX.cm1 поруч із файлом EXE.|Steam поза мережею|Кімната недоступна|Перевірте код кімнати|Лише друзі у Steam|Перевірте версії гри, мапи та плагіна|Не вдалося увійти|Змінився ведучий або версія|Кімнату закрито|Час очікування Steam минув|Помилка Steam|Плагін|Мапа|Ви|Хост|Різні збірки дозволено|Збірка невідома|Версія кімнати невідома|Позивні|Прямо до точки виходу|Спочатку наберіть висоту|Прийнято|Зайнято|Відхилено|Час вийшов|Пауза|Немає відповіді|Виберіть рейс|Зліт|Посадка|Шляхова точка|Після зльоту|Щоб приєднатися знову, відкрийте порожній редактор.|Повторити сигнал про початок".Split('|')},
        {"tr","KLAX Tek|KLAX Çok Oyunculu|Tam görünüm|Çok oyunculu|Ortak radar|Steam arkadaşları   /   1 ev sahibi + 3 konuk|Oda oluştur|Tuşlar|Kod ara|Geri|Katıl|Oda kodu|Temizle|Geri sil|Tamam|Kapat|Kopyala|Onayla|Hazır|Bekliyor|Sürümü denetle|Bu kodu Steam arkadaşlarınla paylaş|Hemen başlat ve sonradan katılıma izin ver|Vardiyayı başlat|Hazır   /   Ev sahibi bekleniyor|Onay bekleniyor|Ayrıl|KLAX.cm1 eksik. ZIP dosyasını oyun klasörüne çıkart.|Harita yüklenemedi|Önce boş bir bölüm düzenleyicisi aç.|Doğru KLAX.cm1 dosyasını EXE dosyasının yanına koy.|Steam çevrimdışı|Oda kullanılamıyor|Oda kodunu denetle|Yalnızca Steam arkadaşları|Oyun, harita ve eklenti sürümlerini denetle|Katılım başarısız|Ev sahibi veya sürüm değişti|Oda kapandı|Steam zaman aşımı|Steam hatası|Eklenti|Harita|Sen|Kurucu|Farklı derlemelere izin verilir|Derleme bulunamadı|Oda sürümü bulunamadı|Çağrı kodları|Doğrudan çıkışa|Önce yüksel|Kabul edildi|Meşgul|Reddedildi|Süresi doldu|Duraklatıldı|Yanıt yok|Uçuş seç|Kalkış|İniş|Rota noktası|Kalkıştan sonra|Yeniden katılmak için boş düzenleyiciye dön.|Başlangıç bildirimini tekrar gönder".Split('|')},
        {"ar","KLAX فردي|KLAX جماعي|عرض كامل|لعب جماعي|رادار مشترك|أصدقاء Steam   /   مضيف واحد وثلاثة ضيوف|إنشاء غرفة|المفاتيح|بحث بالرمز|رجوع|انضمام|رمز الغرفة|مسح الكل|حذف حرف|تم|إغلاق|نسخ|قبول|جاهز|انتظار|تحقق من الإصدار|شارك الرمز مع أصدقائك على Steam|ابدأ الآن واسمح بالانضمام لاحقا|بدء المناوبة|جاهز   /   بانتظار المضيف|بانتظار الموافقة|مغادرة|ملف KLAX.cm1 مفقود. فك الضغط في مجلد اللعبة|تعذر تحميل الخريطة|افتح محرر مراحل فارغا أولا|ضع ملف KLAX.cm1 الصحيح بجوار ملف تشغيل اللعبة|لا يوجد اتصال بخدمة Steam|الغرفة غير متاحة|تحقق من رمز الغرفة|لأصدقاء Steam فقط|تحقق من إصدارات اللعبة والخريطة والإضافة|تعذر الانضمام|تغير المضيف أو الإصدار|أغلقت الغرفة|انتهت مهلة الاتصال بخدمة Steam|خطأ في Steam|الإضافة|الخريطة|أنت|المضيف|يسمح باختلاف رقم البناء|رقم البناء غير متاح|إصدار الغرفة غير متاح|نداءات الرحلات|مباشرة إلى المخرج|اصعد أولا|مقبول|مشغول|مرفوض|انتهت المهلة|متوقف مؤقتا|لا رد|اختر رحلة|إقلاع|هبوط|نقطة مسار|بعد الإقلاع|افتح محررًا فارغًا للانضمام مجددًا.|إعادة إرسال إشعار البدء".Split('|')},
    };
    static readonly Dictionary<string,int> keys=new Dictionary<string,int>();
    static readonly Dictionary<string,Font> fonts=new Dictionary<string,Font>();
    static string previous,language;
    static Font face;
    static string[] labels;
    static Ui(){
        var english=rows["en"];
        for(int i=0;i<english.Length;i++)keys.Add(english[i],i);
    }
    static Font GetFont(string lang){
        string group=lang=="ar" || lang=="ja" || lang=="ko" || lang.StartsWith("zh")?lang:"latin";
        Font f;
        if(fonts.TryGetValue(group,out f) && f)return f;
        var names=new List<string>();
        switch(group){
            case "zh-Hans":names.AddRange(new[]{"Microsoft YaHei","Noto Sans CJK SC","Noto Sans SC","WenQuanYi Zen Hei"});break;
            case "zh-Hant":names.AddRange(new[]{"Microsoft JhengHei","Noto Sans CJK TC","Noto Sans TC"});break;
            case "ja":names.AddRange(new[]{"Yu Gothic","Meiryo","Noto Sans CJK JP","Noto Sans JP"});break;
            case "ko":names.AddRange(new[]{"Malgun Gothic","Noto Sans CJK KR","Noto Sans KR"});break;
            case "ar":names.AddRange(new[]{"Arial","Noto Sans Arabic","Noto Naskh Arabic","DejaVu Sans"});break;
        }
        names.AddRange(new[]{"Segoe UI","Arial","Noto Sans","Liberation Sans","DejaVu Sans","Noto Sans CJK SC","Noto Sans CJK TC","Noto Sans CJK JP","Noto Sans CJK KR","Noto Sans Arabic","Microsoft YaHei","Microsoft JhengHei","Yu Gothic","Meiryo","Malgun Gothic"});
        f=Font.CreateDynamicFontFromOSFont(names.ToArray(),24);
        if(!f)f=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fonts[group]=f;return f;
    }
    // Wine prefixes can expose a partial desktop font set. Try a dynamic
    // font already loaded by the game before falling back to English.
    static bool Covers(Font font,string[] strings){
        if(!font || !font.dynamic)return false;
        foreach(string s in strings)
            foreach(char c in s)if(!font.HasCharacter(c))return false;
        return true;
    }
    static Font GameFont(string[] strings){
        foreach(var f in Resources.FindObjectsOfTypeAll<Font>())
            if(Covers(f,strings))return f;
        return null;
    }
    internal static string Language {
        get {
            var locale=LocalizationSettings.SelectedLocale;
            string code=locale==null?"en":locale.Identifier.Code;
            if(previous==code && face)return language;
            string lang=Words.Locale(code);
            string[] next;
            if(!rows.TryGetValue(lang,out next))next=rows["en"];
            if(lang=="ar")next=Array.ConvertAll(next,s=>ArabicSupport.ArabicFixer.Fix(s,false,false));
            face=GetFont(lang);
            if(!Covers(face,next))face=GameFont(next);
            if(!face){
                Sector.Logger.LogWarning("KLAX font missing for "+lang+". Using English.");
                lang="en";face=GetFont(lang);next=rows[lang];
            }
            previous=code;language=lang;labels=next;
            return language;
        }
    }
    internal static Font Face {get{return face;}}
    internal static string T(string key){
        int i;
        if(keys.TryGetValue(key,out i))return labels[i];
        if(key.StartsWith("Join failed   /   ",StringComparison.Ordinal))
            return T("Join failed")+key.Substring(11);
        if(key.StartsWith("Steam   /   ",StringComparison.Ordinal))
            return T("Steam error")+key.Substring(5);
        return key;
    }
 }
}
