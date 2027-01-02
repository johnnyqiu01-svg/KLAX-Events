using System.Collections.Generic;
namespace KLAX {
 public sealed partial class Sector {
    static readonly Dictionary<string,string[]> sixLabels=new Dictionary<string,string[]>{
        {"en","Report bug|LAX departure bank|Extra departures|Next|Save locally|Cancel|Describe what happened|Saved|Save failed|Basic|Detailed|Export|Recent alerts|Saved on this device only|Completed|Cancelled|Compact|Resync|By traffic|Early end".Split('|')},
        {"zh-Hans","报告问题|洛杉矶离港高峰|增加离港航班|下一条|本地保存|取消|请描述发生的问题|已保存|保存失败|基本|详细|导出|近期警报|仅保存在此设备上|完成|已取消|紧凑|重新同步|受流量影响|提前结束".Split('|')},
        {"zh-Hant","回報問題|洛杉磯離場高峰|額外離場航班|下一條|儲存至本機|取消|請描述發生的問題|已儲存|儲存失敗|基本|詳細|匯出|近期警報|僅儲存在此裝置上|完成|已取消|精簡|重新同步|受流量影響|提前結束".Split('|')},
        {"ja","不具合を報告|LAX出発ラッシュ|追加出発便|次|端末に保存|キャンセル|問題の内容を入力|保存しました|保存失敗|基本|詳細|出力|最近の警告|この端末にのみ保存|完了|中止|コンパクト|再同期|混雑のため|早期終了".Split('|')},
        {"ko","버그 신고|LAX 출발 집중|추가 출발편|다음|기기에 저장|취소|문제를 설명하세요|저장됨|저장 실패|기본|상세|내보내기|최근 경고|이 기기에만 저장|완료|취소됨|간략히|재동기화|교통 혼잡|조기 종료".Split('|')},
        {"fr","Signaler un bug|Vague de départs LAX|Départs ajoutés|Suivante|Enregistrer ici|Annuler|Décrivez le problème|Enregistré|Échec|Basique|Détaillé|Exporter|Alertes récentes|Sur cet appareil uniquement|Terminé|Annulé|Compact|Resynchroniser|Trafic|Fin anticipée".Split('|')},
        {"de","Fehler melden|Abflugwelle LAX|Zusätzliche Abflüge|Nächste|Lokal speichern|Abbrechen|Was ist passiert?|Gespeichert|Speicherfehler|Basis|Detail|Export|Letzte Warnungen|Nur lokal gespeichert|Beendet|Abgesagt|Kompakt|Abgleichen|Verkehr|Vorzeitig beendet".Split('|')},
        {"nl","Bug melden|Vertrekgolf LAX|Extra vluchten|Volgende|Lokaal opslaan|Annuleren|Beschrijf het probleem|Opgeslagen|Opslaan mislukt|Basis|Uitgebreid|Exporteren|Recente meldingen|Alleen op dit apparaat|Voltooid|Geannuleerd|Compact|Hersynchroniseren|Verkeer|Vroeg gestopt".Split('|')},
        {"es","Informar de error|Oleada de salidas LAX|Salidas extra|Siguiente|Guardar localmente|Cancelar|Describe el problema|Guardado|Error al guardar|Básico|Detallado|Exportar|Avisos recientes|Solo en este dispositivo|Completado|Cancelado|Compacto|Resincronizar|Tráfico|Fin anticipado".Split('|')},
        {"pt","Relatar erro|Pico de partidas LAX|Partidas extras|Próxima|Salvar localmente|Cancelar|Descreva o problema|Salvo|Falha ao salvar|Básico|Detalhado|Exportar|Alertas recentes|Somente neste dispositivo|Concluído|Cancelado|Compacto|Ressincronizar|Tráfego|Fim antecipado".Split('|')},
        {"pl","Zgłoś błąd|Fala odlotów LAX|Dodatkowe odloty|Następny|Zapisz lokalnie|Anuluj|Opisz problem|Zapisano|Błąd zapisu|Podstawowy|Szczegółowy|Eksportuj|Ostatnie alarmy|Tylko na tym urządzeniu|Ukończono|Anulowano|Kompaktowy|Synchronizuj|Ruch|Wcześniejszy koniec".Split('|')},
        {"ru","Сообщить об ошибке|Пик вылетов LAX|Доп. вылеты|Далее|Сохранить локально|Отмена|Опишите проблему|Сохранено|Ошибка записи|Базовый|Подробный|Экспорт|Недавние тревоги|Только на этом устройстве|Завершено|Отменено|Компактно|Синхронизация|Трафик|Досрочный конец".Split('|')},
        {"uk","Повідомити про збій|Пік вильотів LAX|Додаткові вильоти|Далі|Зберегти локально|Скасувати|Опишіть проблему|Збережено|Помилка запису|Базовий|Докладний|Експорт|Останні сповіщення|Лише на цьому пристрої|Завершено|Скасовано|Стисло|Синхронізувати|Рух|Достроковий кінець".Split('|')},
        {"tr","Hata bildir|LAX kalkış yoğunluğu|Ek kalkışlar|Sıradaki|Yerel kaydet|İptal|Sorunu açıklayın|Kaydedildi|Kayıt hatası|Temel|Ayrıntılı|Dışa aktar|Son uyarılar|Yalnızca bu cihazda|Tamamlandı|İptal edildi|Kompakt|Eşitle|Trafik|Erken bitti".Split('|')},
        {"ar","إبلاغ عن خلل|موجة إقلاع|رحلات إضافية|التالي|حفظ محلي|إلغاء|صف المشكلة|تم الحفظ|فشل الحفظ|أساسي|مفصل|تصدير|آخر التنبيهات|على هذا الجهاز فقط|اكتمل|ألغي|مضغوط|مزامنة|حركة الطيران|انتهاء مبكر".Split('|')},
    };
    internal static string Raw6(int key){
        string[] row;
        return (sixLabels.TryGetValue(Ui.Language,out row)?row:sixLabels["en"])[key];
    }
    string B(int k){return Local(Raw6(k));}
 }
}