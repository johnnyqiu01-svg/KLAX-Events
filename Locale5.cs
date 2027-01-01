using System.Collections.Generic;
namespace KLAX {
 internal static class Locale5 {
    static readonly Dictionary<string,string[]> labels=new Dictionary<string,string[]>{
        {"en","Engine failure|Bird strike|Presidential departure|Low fuel|Catalina shuttle|Santa Monica traffic|Radio failure|Missed approach|Events|Practice|Wind|Off|Events only|On|Interval|Adaptive|Cursors|Rename|Move|Place|Link|Delete|End event|Awaiting host upgrade|Ping|Handoff|Return to LAX|Avoid the marked area|Protect the formation|Prioritize landing|Keep clear of the crossing|Last clearance only|Resequence the arrival".Split('|')},
        {"zh-Hans","发动机故障|鸟击|总统专机起飞|燃油不足|卡塔利娜穿梭机|圣莫尼卡航班|无线电故障|复飞|事件|练习|风|关闭|仅事件期间|开启|间隔|动态调整|光标|改名|移动|放置|连接|删除|结束事件|等待主机升级|标记|移交|返航洛杉矶|避开标记区域|避开专机编队|优先安排着陆|避开穿越航线|仅执行最后指令|重新安排进近".Split('|')},
        {"zh-Hant","發動機故障|鳥擊|總統專機起飛|燃油不足|卡塔利娜穿梭機|聖莫尼卡航班|無線電故障|重飛|事件|練習|風|關閉|僅事件期間|開啟|間隔|動態調整|游標|改名|移動|放置|連接|刪除|結束事件|等待主機升級|標記|移交|返航洛杉磯|避開標記區域|避開專機編隊|優先安排降落|避開穿越航線|僅執行最後指令|重新安排進場".Split('|')},
        {"ja","エンジン故障|鳥衝突|大統領専用機の出発|燃料不足|カタリナ便|サンタモニカ便|無線故障|着陸復行|イベント|練習|風|オフ|イベントのみ|オン|間隔|自動調整|カーソル|名前変更|移動|配置|接続|削除|終了|ホストの強化待ち|マーク|引き継ぎ|LAXに帰投|表示区域を避ける|編隊を避ける|優先着陸|横断経路を避ける|最後の指示のみ有効|進入順を再調整".Split('|')},
        {"ko","엔진 고장|조류 충돌|대통령 전용기 출발|연료 부족|카탈리나 셔틀|산타모니카 항공편|무전 고장|복행|이벤트|연습|바람|끄기|이벤트 중만|켜기|간격|자동 조절|커서|이름 변경|이동|배치|연결|삭제|이벤트 종료|호스트 업그레이드 대기|표시|인계|LAX로 회항|표시 구역 회피|편대 회피|착륙 우선|횡단 경로 회피|마지막 지시만 유효|접근 순서 재조정".Split('|')},
        {"fr","Panne moteur|Péril aviaire|Départ présidentiel|Carburant bas|Navette Catalina|Trafic de Santa Monica|Panne radio|Remise de gaz|Événements|Exercice|Vent|Non|Événements|Oui|Délai|Adaptatif|Curseurs|Renommer|Déplacer|Placer|Relier|Supprimer|Terminer|Amélioration en attente|Signaler|Transfert|Retour à LAX|Évitez la zone|Protégez la formation|Atterrissage prioritaire|Évitez la traversée|Dernier ordre maintenu|Réinsérez le vol".Split('|')},
        {"de","Triebwerksausfall|Vogelschlag|Präsidentenabflug|Treibstoff knapp|Catalina-Pendelverkehr|Santa Monica|Funkausfall|Durchstarten|Ereignisse|Übung|Wind|Aus|Bei Ereignissen|An|Abstand|Adaptiv|Zeiger|Umbenennen|Verschieben|Platzieren|Verbinden|Löschen|Beenden|Warte auf Host-Upgrade|Markieren|Übergabe|Zurück nach LAX|Gebiet meiden|Formation schützen|Landung bevorzugen|Kreuzung meiden|Letzter Befehl bleibt|Anflug neu einordnen".Split('|')},
        {"es","Fallo de motor|Choque con aves|Salida presidencial|Poco combustible|Enlace Catalina|Tráfico de Santa Mónica|Fallo de radio|Aproximación frustrada|Eventos|Práctica|Viento|No|Solo eventos|Sí|Intervalo|Adaptativo|Cursores|Renombrar|Mover|Colocar|Enlazar|Borrar|Finalizar|Esperando mejora|Marcar|Transferir|Regreso a LAX|Evita la zona|Protege la formación|Prioriza el aterrizaje|Evita el cruce|Mantiene la última orden|Reordena la llegada".Split('|')},
        {"pt","Falha no motor|Colisão com aves|Partida presidencial|Pouco combustível|Ponte Catalina|Tráfego de Santa Monica|Falha no rádio|Arremetida|Eventos|Treino|Vento|Não|Só eventos|Sim|Intervalo|Adaptável|Cursores|Renomear|Mover|Colocar|Ligar|Excluir|Encerrar|Aguardando melhoria|Marcar|Transferir|Retorno a LAX|Evite a área|Proteja a formação|Priorize o pouso|Evite o cruzamento|Última ordem mantida|Reposicione a chegada".Split('|')},
        {"nl","Motorstoring|Vogelaanvaring|Presidentieel vertrek|Weinig brandstof|Catalina-shuttle|Santa Monica-verkeer|Radiostoring|Doorstart|Gebeurtenissen|Oefenen|Wind|Uit|Bij events|Aan|Interval|Adaptief|Cursors|Hernoemen|Verplaatsen|Plaatsen|Koppelen|Verwijderen|Stoppen|Wacht op upgrade|Markeer|Overdracht|Terug naar LAX|Vermijd de zone|Bescherm de formatie|Geef landing voorrang|Vermijd de kruising|Laatste opdracht blijft|Plan de nadering opnieuw".Split('|')},
        {"pl","Awaria silnika|Zderzenie z ptakiem|Odlot prezydenta|Mało paliwa|Lot na Catalinę|Ruch Santa Monica|Awaria radia|Odejście na drugi krąg|Zdarzenia|Trening|Wiatr|Wył.|Tylko zdarzenia|Wł.|Odstęp|Adaptacyjny|Kursory|Zmień nazwę|Przesuń|Umieść|Połącz|Usuń|Zakończ|Czekaj na ulepszenie|Wskaż|Przekaż|Powrót do LAX|Omiń strefę|Chroń formację|Pierwszeństwo lądowania|Omiń przecięcie|Ostatnia komenda|Zmień kolejność podejścia".Split('|')},
        {"ru","Отказ двигателя|Удар птицы|Вылет президента|Мало топлива|Рейс на Каталину|Рейс Санта-Моники|Отказ связи|Уход на второй круг|События|Практика|Ветер|Выкл.|При событиях|Вкл.|Интервал|Адаптивно|Курсоры|Имя|Переместить|Поставить|Связать|Удалить|Завершить|Ожидание улучшения|Метка|Передача|Возврат в LAX|Обходите зону|Охраняйте строй|Приоритет посадки|Избегайте пересечения|Последняя команда|Назначьте новый заход".Split('|')},
        {"uk","Відмова двигуна|Зіткнення з птахом|Виліт президента|Мало пального|Рейс на Каталіну|Рух Санта-Моніки|Відмова зв’язку|Друге коло|Події|Практика|Вітер|Вимк.|Під час подій|Увімк.|Інтервал|Адаптивно|Курсори|Ім’я|Перемістити|Розмістити|З’єднати|Видалити|Завершити|Очікування покращення|Мітка|Передача|Повернення в LAX|Оминайте зону|Захистіть стрій|Пріоритет посадки|Уникайте перетину|Остання команда|Повторіть захід".Split('|')},
        {"tr","Motor arızası|Kuş çarpması|Başkanlık kalkışı|Az yakıt|Catalina servisi|Santa Monica trafiği|Telsiz arızası|Pas geçme|Olaylar|Alıştırma|Rüzgâr|Kapalı|Olaylarda|Açık|Aralık|Uyarlamalı|İmleçler|Adlandır|Taşı|Yerleştir|Bağla|Sil|Bitir|Yükseltme bekleniyor|İşaret|Devir|LAX’e dönüş|Bölgeden kaçının|Kolu koruyun|İnişe öncelik verin|Geçişten kaçının|Son talimat geçerli|Yaklaşmayı yeniden sırala".Split('|')},
        {"ar","عطل المحرك|اصطدام بطائر|إقلاع الرئاسة|وقود منخفض|رحلة كاتالينا|حركة سانتا مونيكا|عطل اللاسلكي|إعادة الاقتراب|أحداث|تدريب|الرياح|إيقاف|أثناء الأحداث|تشغيل|الفاصل|تكيفي|المؤشرات|تسمية|نقل|وضع|ربط|حذف|إنهاء|بانتظار الترقية|إشارة|تسليم|عودة للمطار|تجنب المنطقة|احم التشكيل|أولوية الهبوط|تجنب التقاطع|آخر أمر فقط|أعد ترتيب الوصول".Split('|')}
    };
    internal static string Raw(int key){
        string[] row;
        if(!labels.TryGetValue(Ui.Language,out row))row=labels["en"];
        return row[key];
    }
    internal static string Brief(Notice n,string[] w){
        if(n.Stage==3)return w[12]+"   +3";
        if(n.Stage==0&&(n.Kind==16||n.Kind==19||n.Kind==22||n.Kind==23))return w[15];
        return Raw(new[]{26,27,28,29,30,30,31,32}[n.Kind-16]);
    }
 }
}
