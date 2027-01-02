using System;
using System.Collections.Generic;
using UnityEngine;
using BepInEx.Configuration;

namespace KLAX {
 internal static class LogWords {
    static readonly Dictionary<string,string[]> rows=new Dictionary<string,string[]>{
        {"en","Logs|Local diagnostics|Help troubleshoot lag and multiplayer issues.|Logs record timing, traffic, commands and sync details.|Off by default. Up to 2 MiB on this device. No uploads.|Change this anytime with the Logs button.|Keep off|Enable logging|Delete logs|Turn off logging and delete both log files?|Saved reports and exports will stay on this device.|Logs deleted|Could not delete logs|Export a local copy?|The logs may cover several sessions. Review before sharing.|Turn off logging|Logging is off|Logging is on|Cancel|Save copy|Logs include session IDs but exclude report text.".Split('|')},
        {"zh-Hans","日志|本地诊断|帮助排查卡顿和多人游戏问题。|日志记录性能、航班、指令和同步信息。|默认关闭。仅保存在本机，最多 2 MiB，不会上传。|可随时通过“日志”按钮更改。|保持关闭|启用日志|删除日志|关闭日志记录并删除两个日志文件？|已保存的报告和导出文件会保留在本机。|日志已删除|无法删除日志|导出本地副本？|日志可能包含多次游戏的记录，分享前请先检查。|关闭日志|日志已关闭|日志已开启|取消|保存副本|日志包含会话标识，不包含报告正文。".Split('|')},
        {"zh-Hant","日誌|本機診斷|協助排查卡頓和多人遊戲問題。|日誌會記錄效能、航班、指令與同步資訊。|預設關閉。僅儲存於本機，最多 2 MiB，不會上傳。|可隨時使用「日誌」按鈕變更設定。|保持關閉|啟用日誌|刪除日誌|關閉記錄並刪除兩個日誌檔？|已儲存的報告與匯出檔案會保留在本機。|日誌已刪除|無法刪除日誌|匯出本機副本？|日誌可能包含多次遊戲的記錄，分享前請先檢查。|關閉日誌|日誌已關閉|日誌已啟用|取消|儲存副本|日誌含工作階段識別碼，不含報告內容。".Split('|')},
        {"ja","ログ|ローカル診断|遅延やマルチプレイの不具合の調査に役立ちます。|処理時間、機体、指示、同期の情報を記録します。|初期設定はオフ。端末に最大 2 MiB 保存し、送信しません。|「ログ」ボタンでいつでも変更できます。|オフのまま|ログを有効化|ログを削除|記録を停止して両方のログを削除しますか？|保存した報告と書き出したファイルは端末に残ります。|ログを削除しました|ログを削除できません|端末にコピーを保存しますか？|複数のプレイ記録を含む場合があります。共有前にご確認ください。|記録を停止|ログはオフです|ログはオンです|キャンセル|コピーを保存|セッション ID を含みますが、報告本文は含みません。".Split('|')},
        {"ko","로그|로컬 진단|지연과 멀티플레이 문제를 파악하는 데 도움이 됩니다.|처리 시간, 항공편, 지시 및 동기화 정보를 기록합니다.|기본값은 꺼짐입니다. 기기에 최대 2 MiB를 저장하며 업로드하지 않습니다.|로그 버튼으로 언제든지 변경할 수 있습니다.|꺼진 상태 유지|로그 켜기|로그 삭제|기록을 끄고 두 로그 파일을 삭제할까요?|저장된 보고서와 내보낸 파일은 기기에 남습니다.|로그 삭제 완료|로그를 삭제하지 못했습니다|이 기기에 사본을 저장할까요?|여러 세션이 포함될 수 있으니 공유 전에 확인하세요.|로그 끄기|로그 꺼짐|로그 켜짐|취소|사본 저장|세션 ID는 포함되지만 보고서 본문은 제외됩니다.".Split('|')},
        {"fr","Journaux|Diagnostic local|Pour analyser les ralentissements et le jeu en réseau.|Durées, trafic, commandes et synchronisation sont consignés.|Désactivé par défaut. 2 Mio sur cet appareil. Aucun envoi.|Modifiable à tout moment dans Journaux.|Laisser désactivé|Activer les journaux|Supprimer les journaux|Désactiver et supprimer les deux journaux ?|Les rapports et copies exportées seront conservés.|Journaux supprimés|Échec de la suppression|Exporter une copie locale ?|Plusieurs sessions peuvent y figurer. Vérifiez avant de partager.|Désactiver|Journaux désactivés|Journaux activés|Annuler|Enregistrer la copie|Les identifiants de session sont inclus, les textes des rapports exclus.".Split('|')},
        {"de","Protokolle|Lokale Diagnose|Hilft bei Verzögerungen und Mehrspielerproblemen.|Erfasst Zeiten, Flugverkehr, Befehle und Synchronisierung.|Standardmäßig aus. Bis zu 2 MiB lokal. Kein Upload.|Jederzeit über „Protokolle“ änderbar.|Aus lassen|Protokolle aktivieren|Protokolle löschen|Aufzeichnung stoppen und beide Protokolle löschen?|Gespeicherte Berichte und Exporte bleiben erhalten.|Protokolle gelöscht|Löschen fehlgeschlagen|Lokale Kopie exportieren?|Mehrere Sitzungen möglich. Vor dem Teilen prüfen.|Aufzeichnung stoppen|Protokollierung aus|Protokollierung an|Abbrechen|Kopie speichern|Enthält Sitzungs-IDs, aber keine Berichtstexte.".Split('|')},
        {"nl","Logboeken|Lokale diagnose|Helpt bij vertraging en problemen in multiplayer.|Registreert tijden, vluchten, opdrachten en synchronisatie.|Standaard uit. Maximaal 2 MiB lokaal. Geen uploads.|Altijd aan te passen via Logboeken.|Uit laten|Loggen inschakelen|Logboeken wissen|Loggen stoppen en beide logbestanden wissen?|Bewaarde rapporten en exports blijven op dit apparaat.|Logboeken gewist|Wissen mislukt|Een lokale kopie exporteren?|Kan meerdere sessies bevatten. Controleer vóór het delen.|Loggen stoppen|Loggen staat uit|Loggen staat aan|Annuleren|Kopie opslaan|Bevat sessie-ID’s, maar geen tekst uit rapporten.".Split('|')},
        {"es","Registros|Diagnóstico local|Ayuda a detectar retrasos y fallos en multijugador.|Guarda tiempos, tráfico, órdenes y sincronización.|Desactivado por defecto. Hasta 2 MiB locales. Sin subidas.|Puedes cambiarlo cuando quieras en Registros.|Mantener desactivado|Activar registros|Borrar registros|¿Desactivar y borrar ambos registros?|Se conservarán los informes y las copias exportadas.|Registros borrados|Error al borrar|¿Exportar una copia local?|Puede incluir varias sesiones. Revisa antes de compartir.|Desactivar registros|Registros desactivados|Registros activados|Cancelar|Guardar copia|Incluye los ID de sesión y excluye el texto de los informes.".Split('|')},
        {"pt","Registros|Diagnóstico local|Ajuda a investigar atrasos e problemas no multijogador.|Registra tempos, tráfego, comandos e sincronização.|Desativado por padrão. Até 2 MiB no dispositivo. Sem envio.|Altere quando quiser em Registros.|Manter desativado|Ativar registros|Apagar registros|Desativar e apagar os dois arquivos de registro?|Relatórios e cópias exportadas serão mantidos.|Registros apagados|Falha ao apagar|Exportar uma cópia local?|Pode conter várias sessões. Revise antes de compartilhar.|Desativar registros|Registros desativados|Registros ativados|Cancelar|Salvar cópia|Inclui IDs de sessão, mas não o texto dos relatórios.".Split('|')},
        {"pl","Dzienniki|Diagnostyka lokalna|Pomaga wykrywać opóźnienia i problemy w grze sieciowej.|Zapisuje czasy, ruch, polecenia i dane synchronizacji.|Domyślnie wyłączona. Do 2 MiB lokalnie. Bez wysyłania.|Ustawienie zmienisz w każdej chwili w menu Dzienniki.|Pozostaw wyłączone|Włącz zapis|Usuń dzienniki|Wyłączyć zapis i usunąć oba dzienniki?|Zapisane raporty i eksporty pozostaną na urządzeniu.|Usunięto dzienniki|Nie udało się usunąć|Wyeksportować kopię lokalną?|Dane mogą obejmować kilka sesji. Sprawdź je przed wysłaniem.|Wyłącz zapis|Zapis wyłączony|Zapis włączony|Anuluj|Zapisz kopię|Zawiera identyfikatory sesji, ale nie treść raportów.".Split('|')},
        {"ru","Журналы|Локальная диагностика|Помогает выявить задержки и сетевые ошибки.|Записывает время, рейсы, команды и синхронизацию.|По умолчанию выкл. До 2 МиБ на устройстве. Без отправки.|Изменить выбор можно в разделе «Журналы».|Оставить выкл.|Включить запись|Удалить журналы|Отключить запись и удалить оба журнала?|Сохранённые отчёты и экспортированные файлы останутся.|Журналы удалены|Ошибка удаления|Сохранить локальную копию?|Возможны данные нескольких сеансов. Проверьте перед отправкой.|Отключить запись|Запись выключена|Запись включена|Отмена|Сохранить копию|Включены ID сеансов, но не тексты отчётов.".Split('|')},
        {"uk","Журнали|Локальна діагностика|Допомагає виявити затримки та мережеві помилки.|Записує час, рейси, команди та синхронізацію.|Типово вимкнено. До 2 МіБ на пристрої. Без надсилання.|Вибір можна змінити в розділі «Журнали».|Залишити вимкненим|Увімкнути запис|Видалити журнали|Вимкнути запис і видалити обидва журнали?|Збережені звіти та експортовані файли залишаться.|Журнали видалено|Помилка видалення|Зберегти локальну копію?|Можливі дані кількох сеансів. Перевірте перед надсиланням.|Вимкнути запис|Запис вимкнено|Запис увімкнено|Скасувати|Зберегти копію|Містить ID сеансів, але не тексти звітів.".Split('|')},
        {"tr","Günlükler|Yerel tanılama|Gecikme ve çok oyunculu oyun sorunlarını incelemeye yarar.|Süreleri, trafiği, komutları ve eşitlemeyi kaydeder.|Başta kapalıdır. Cihazda en çok 2 MiB tutar. Yükleme yoktur.|Günlükler düğmesinden istediğiniz zaman değiştirin.|Kapalı kalsın|Kaydı aç|Günlükleri sil|Kayıt kapatılsın ve iki günlük de silinsin mi?|Raporlar ve dışa aktarılan dosyalar cihazda kalır.|Günlükler silindi|Günlükler silinemedi|Yerel kopya dışa aktarılsın mı?|Birden çok oturum içerebilir. Paylaşmadan önce inceleyin.|Kaydı kapat|Kayıt kapalı|Kayıt açık|İptal|Kopyayı kaydet|Oturum kimlikleri yer alır, rapor metinleri yer almaz.".Split('|')},
        {"ar","السجلات|التشخيص المحلي|يساعد في تشخيص التأخر ومشاكل اللعب الجماعي.|يسجل التوقيت والحركة والأوامر والمزامنة.|متوقف افتراضيا. حتى ٢ ميبيبايت على الجهاز بلا رفع.|يمكنك تغيير ذلك من زر السجلات في أي وقت.|إبقاء التسجيل متوقفا|تفعيل التسجيل|حذف السجلات|إيقاف التسجيل وحذف ملفي السجل؟|تبقى التقارير والنسخ المصدرة على هذا الجهاز.|تم حذف السجلات|تعذر الحذف|تصدير نسخة محلية؟|قد تشمل عدة جلسات. راجعها قبل المشاركة.|إيقاف التسجيل|التسجيل متوقف|التسجيل مفعل|إلغاء|حفظ نسخة|تشمل معرفات الجلسات دون نصوص التقارير.".Split('|')},
    };
    static string locale;
    static string[] labels;
    internal static string Text(int key){
        string code=Ui.Language;
        if(labels==null||locale!=code){
            locale=code;
            if(!rows.TryGetValue(code,out labels))labels=rows["en"];
            if(code=="ar")labels=Array.ConvertAll(labels,s=>ArabicSupport.ArabicFixer.Fix(s,false,false));
        }
        return labels[key];
    }
 }
 public sealed partial class Room {
    // Only intercept a KLAX entry point, never a normal editor visit.
    int consentAction;
    void ChooseLogs(bool enable){
        int action=consentAction;
        if(action==0)return;
        Sector.SetChoice(enable);
        consentAction=0;open=false;
        if(action==3)Toggle();
        else Solo(action==1);
    }
    void ConsentCard(){
        GUI.color=Color.white;
        Label(new Rect(18,25,504,36),LogWords.Text(1),heading,true);
        for(int i=0;i<4;i++){
            GUI.color=i==2?new Color(.55f,.9f,1f):Color.white;
            Label(new Rect(16,78+i*36,508,31),LogWords.Text(i+2),line,true);
        }
        GUI.color=Color.white;
        if(Button(new Rect(21,250,243,54),LogWords.Text(6),button))ChooseLogs(false);
        else if(Button(new Rect(276,250,243,54),LogWords.Text(7),button))ChooseLogs(true);
    }
 }
 public sealed partial class Sector {
    internal static bool Tracing {get{return currentSector && currentSector.Detailed;}}
    internal static void TraceInfo(string line){if(Tracing)currentSector.Record(line);}
    static ConfigEntry<bool> chosen;
    internal static bool Decided {get{return chosen!=null&&chosen.Value;}}
    internal static bool Logging {get{return Decided&&diagMode!=null&&diagMode.Value==1;}}
    internal static void SetChoice(bool enable){
        diagMode.Value=enable?1:0;chosen.Value=true;
    }
    int logQuestion;
    void OpenLogs(){
        if(reporting||Room.Visible)return;
        panel=toolsPage=true;placing=false;editId=0;logQuestion=0;
        CancelHold();ResetGestures();selectedPlane=dragId=0;
    }
    void ChangeLogs(bool enable){
        // Flush only while the old choice is valid, then discard rolling counters.
        if(Logging)FlushLog();
        samples.Length=0;verboseUntil=0;SetChoice(enable);
        ResetWindow();statsStart=Time.realtimeSinceStartup;flushAt=statsStart+10;
        frames=0;worstFrame=worstRadar=0;
        if(enable)RecordSession();else awaitingLogTag=false;
    }
    void ConfirmLogs(bool yes){
        int action=logQuestion;logQuestion=0;
        if(action==1){ChangeLogs(yes);return;}
        if(!yes||Journal.status==1)return;
        if(action==2){ChangeLogs(false);Journal.DeleteLogs();}
        else if(action==3){FlushLog();Journal.Save(Header()+"\n"+Evidence()+"\n",true);}
    }
    void LogDialog(){
        int q=logQuestion;
        Fit(new Rect(23,92,620,42),LogWords.Text(q==1?1:q==2?9:13),title);
        if(q==1){
            for(int i=0;i<4;i++)Fit(new Rect(22,143+i*34,622,30),LogWords.Text(i+2),caption);
        }else{
            Fit(new Rect(20,153,626,32),LogWords.Text(q==2?10:14),caption);
            Fit(new Rect(20,192,626,32),q==2?"flight.log   /   previous.log":LogWords.Text(20),caption);
            Fit(new Rect(20,233,626,31),"BepInEx/KLAX",caption);
        }
        if(Tile(32,312,294,LogWords.Text(q==1?6:18)))ConfirmLogs(false);
        else if(Tile(340,312,294,LogWords.Text(q==1?7:q==2?8:19)))ConfirmLogs(true);
    }
    void ToolsPanel(){
        if(logQuestion!=0){LogDialog();return;}
        bool on=Logging;
        if(Tile(18,80,196,LogWords.Text(on?15:7),on)){
            if(on)ChangeLogs(false);else logQuestion=1;
        }
        if(on){
            if(Tile(222,80,209,B(10)+(Detailed?" "+Words.Timer((int)(verboseUntil-Time.realtimeSinceStartup)):"   02:00"),Detailed))
                verboseUntil=Detailed?0:Time.realtimeSinceStartup+120;
        }
        if(Tile(439,80,206,B(16),compact.Value))compact.Value=!compact.Value;
        if(Tile(18,120,196,LogWords.Text(8))&&Journal.status!=1)logQuestion=2;
        if(Tile(222,120,209,B(11))&&Journal.status!=1)logQuestion=3;
        Fit(new Rect(439,120,206,31),Journal.status==1?Ui.T("Waiting"):Journal.status==3?LogWords.Text(11):
            Journal.status==-2?LogWords.Text(12):Journal.status<0||Journal.fault?B(8):Journal.status==2?B(7):B(13),caption);
        Fit(new Rect(20,159,625,25),LogWords.Text(on?17:16)+"   /   BepInEx/KLAX",caption);
        Fit(new Rect(20,190,625,24),B(12),title);
        for(int i=0;i<recent.Count;i++)Fit(new Rect(20,216+23*i,625,23),recent[recent.Count-i-1],caption);
        if(Tile(18,367,220,"<   KLAX"))toolsPage=false;
        if(guest&&Tile(421,367,224,B(17)))Reconnect();
    }
 }
}
