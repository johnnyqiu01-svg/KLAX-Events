using System.Linq;
namespace KLAX {
 internal static partial class Words {
    internal static string ExitHint(string language){
        switch(language){
            case "zh-Hans":return "移交前请爬升至中空或高空";
            case "zh-Hant":return "移交前請爬升至中空或高空";
            case "ja":return "引き継ぎ前に中高度以上へ上昇";
            case "ko":return "인계 전 중고도 이상으로 상승";
            case "fr":return "Transfert à altitude normale ou haute";
            case "it":return "Trasferimento a quota normale o alta";
            case "de":return "Übergabe auf normaler oder hoher Flughöhe";
            case "nl":return "Overdracht op normale of grote hoogte";
            case "es":return "Transferencia a altitud normal o alta";
            case "pt":return "Transferência em altitude normal ou alta";
            case "pl":return "Przekazanie na normalnej lub dużej wysokości";
            case "ru":return "Передача на средней или большой высоте";
            case "uk":return "Передача на середній або великій висоті";
            case "tr":return "Devir için normal veya yüksek irtifa";
            case "ar":return "التسليم على ارتفاع عادي أو عالٍ";
            case "hu":return "Átadás normál vagy nagy magasságon";
            case "sr":return "Predaja na normalnoj ili velikoj visini";
            default:return "Handoff requires Normal or High altitude";
        }
    }
    static Words(){
        Add("en","Pacific evening bank|Runway preferences|Shoreline departure|Over-ocean operations|Bay rescue|Medical diversion|VFR crossing|Heavy wake|Stadium flyover|Earthquake response|Land the west arrivals|Outer arrivals, inner departures|Fly straight west to SHORE|North arrivals from sea, south departures to sea|Avoid the helicopter search ring|Land MED before time runs out|VFR route is advisory|Land HEAVY, then space the next arrival|Avoid the flyover ring|Two staggered checks");
        Add("zh-Hans","太平洋晚高峰|跑道优先分配|海岸离场|海上起降|海湾救援|医疗备降|目视穿越|重型机尾流|体育场飞越|震后检查|引导西侧来机降落|外侧降落，内侧起飞|向西直飞至 SHORE|北侧从海上进场，南侧向海上离场|避开直升机搜索圈|倒计时结束前让 MED 降落|目视航线仅供提示|HEAVY 降落后保持间隔|避开飞越保护圈|分两次检查");
        Add("zh-Hant","太平洋晚高峰|跑道優先分配|海岸離場|海上起降|海灣救援|醫療轉降|目視穿越|重型機尾流|體育場飛越|震後檢查|引導西側來機降落|外側降落，內側起飛|向西直飛至 SHORE|北側從海上進場，南側向海上離場|避開直升機搜索圈|倒數結束前讓 MED 降落|目視航線僅供提示|HEAVY 降落後保持間隔|避開飛越保護圈|分兩次檢查");
        Add("ja","太平洋の夕方便|優先滑走路|海岸出発|洋上運用|湾内救助|緊急医療着陸|VFR 横断|後方乱気流|競技場上空飛行|地震対応|西からの到着機を着陸させる|外側で着陸、内側で離陸|SHORE まで西に直進|北は海から進入、南は海へ出発|ヘリの捜索範囲を回避|時間内に MED を着陸させる|VFR 経路は参考表示|HEAVY 着陸後は間隔を確保|飛行保護区域を回避|順番に2回点検");
        Add("ko","태평양 저녁 혼잡|활주로 우선 배정|해안 출발|해상 운항|만 구조 작업|의료 긴급 착륙|VFR 횡단|후류 난기류|경기장 상공 비행|지진 대응|서쪽 도착기 착륙 유도|외측 착륙, 내측 이륙|SHORE까지 서쪽으로 직진|북쪽은 바다에서 진입, 남쪽은 바다로 출발|헬기 수색 구역 회피|시간 내 MED 착륙|VFR 경로는 참고용|HEAVY 착륙 후 간격 유지|상공 비행 보호 구역 회피|두 차례 순차 점검");
        Add("fr","Vague du soir|Pistes préférées|Départ côtier|Opérations sur mer|Secours en baie|Déroutement médical|Traversée VFR|Turbulence de sillage|Survol du stade|Séisme|Posez les vols venant de l’ouest|Arrivées à l’extérieur, départs au centre|Cap ouest sans virer jusqu’à SHORE|Au nord depuis la mer, au sud vers la mer|Évitez la zone de recherche de l’hélicoptère|Posez MED avant la fin du délai|Trajet VFR indicatif|Espacez les arrivées après HEAVY|Évitez le cercle de survol|Deux inspections successives");
        Add("de","Abendwelle|Pistenvorzug|Küstenabflug|Seebetrieb|Seenotrettung|Medizinische Umleitung|VFR-Querung|Wirbelschleppen|Stadionüberflug|Erdbeben|Westanflüge landen lassen|Außen landen, innen starten|Geradeaus nach Westen bis SHORE|Im Norden vom Meer, im Süden zum Meer|Suchkreis des Helikopters meiden|MED vor Ablauf landen lassen|VFR-Route nur als Hinweis|Nach HEAVY Abstand halten|Überflugkreis meiden|Zwei versetzte Prüfungen");
        Add("nl","Avondpiek|Voorkeursbanen|Kustvertrek|Zeeoperaties|Redding op zee|Medische uitwijking|VFR-kruising|Zogturbulentie|Stadionvlucht|Aardbeving|Laat westelijk verkeer landen|Buiten landen, binnen opstijgen|Recht naar het westen tot SHORE|Noord vanaf zee, zuid naar zee|Vermijd de zoekcirkel van de heli|Laat MED op tijd landen|VFR-route is indicatief|Houd afstand na HEAVY|Vermijd de vliegcirkel|Twee opeenvolgende inspecties");
        Add("es","Oleada vespertina|Pistas preferentes|Salida costera|Operación sobre el mar|Rescate en la bahía|Desvío médico|Cruce VFR|Estela turbulenta|Sobrevuelo del estadio|Terremoto|Aterriza los vuelos del oeste|Llegadas por fuera, salidas por dentro|Recto al oeste hasta SHORE|Norte desde el mar, sur hacia el mar|Evita el círculo del helicóptero|Aterriza MED a tiempo|Ruta VFR informativa|Deja espacio tras HEAVY|Evita el círculo del sobrevuelo|Dos inspecciones escalonadas");
        Add("pt","Pico da tarde|Pistas preferenciais|Partida costeira|Operação sobre o mar|Resgate na baía|Desvio médico|Travessia VFR|Turbulência de esteira|Sobrevoo do estádio|Terremoto|Pouse os voos do oeste|Chegadas por fora, partidas por dentro|Siga a oeste até SHORE sem virar|Norte do mar, sul para o mar|Evite o círculo do helicóptero|Pouse MED a tempo|Rota VFR informativa|Dê espaço após HEAVY|Evite o círculo do sobrevoo|Duas inspeções sucessivas");
        Add("pl","Wieczorny szczyt|Preferowane pasy|Odlot nad brzeg|Loty nad morzem|Ratunek w zatoce|Przekierowanie medyczne|Przelot VFR|Turbulencja w śladzie|Przelot nad stadionem|Trzęsienie ziemi|Ląduj lotami z zachodu|Lądowania na zewnętrznych, starty na wewnętrznych|Prosto na zachód do SHORE|Północ od morza, południe ku morzu|Omijaj krąg śmigłowca|Posadź MED na czas|Trasa VFR tylko informacyjna|Zachowaj odstęp po HEAVY|Omijaj krąg przelotu|Dwie kolejne kontrole");
        Add("ru","Вечерний пик|Выбор полос|Вылет к побережью|Полёты над морем|Спасение в заливе|Медицинская посадка|Пересечение ПВП|Спутный след|Пролёт над стадионом|Землетрясение|Посадите рейсы с запада|Посадка на внешних, взлёт с внутренних|Прямо на запад до SHORE|На севере с моря, на юге к морю|Обходите круг поиска вертолёта|Посадите MED до конца отсчёта|Маршрут ПВП для сведения|Соблюдайте интервал после HEAVY|Обходите зону пролёта|Две проверки по очереди");
        Add("uk","Вечірній пік|Вибір смуг|Виліт до узбережжя|Польоти над морем|Порятунок у затоці|Медична посадка|Перетин ПВП|Супутній слід|Проліт над стадіоном|Землетрус|Посадіть рейси із заходу|Посадка на зовнішніх, зліт із внутрішніх|Прямо на захід до SHORE|На півночі з моря, на півдні до моря|Оминайте зону пошуку гелікоптера|Посадіть MED вчасно|Маршрут ПВП для довідки|Збережіть інтервал після HEAVY|Оминайте зону прольоту|Дві послідовні перевірки");
        Add("tr","Akşam yoğunluğu|Pist tercihleri|Kıyı kalkışı|Deniz operasyonları|Körfezde kurtarma|Tıbbi yönlendirme|VFR geçişi|Kuyruk türbülansı|Stadyum geçişi|Deprem müdahalesi|Batıdan gelenleri indir|Dış pistlere iniş, iç pistlerden kalkış|SHORE noktasına kadar batıya düz uç|Kuzeyde denizden iniş, güneyde denize kalkış|Helikopter arama alanından kaçın|MED uçağını zamanında indir|VFR rotası bilgilendirme amaçlı|HEAVY sonrasında aralık bırak|Geçiş çemberinden kaçın|İki aşamalı kontrol");
        Add("ar","ذروة المساء|تفضيلات المدارج|المغادرة الساحلية|عمليات فوق البحر|إنقاذ في الخليج|تحويل طبي|عبور بصري|اضطراب خلفي|تحليق فوق الملعب|استجابة للزلزال|أنزل الرحلات القادمة من الغرب|الهبوط بالخارج والإقلاع بالداخل|تابع غربا دون انعطاف حتى SHORE|الشمال من البحر والجنوب نحو البحر|تجنب دائرة بحث المروحية|أنزل MED قبل انتهاء الوقت|مسار العبور للإرشاد فقط|اترك مسافة بعد HEAVY|تجنب دائرة التحليق|فحصان متتاليان");
        Add("hu","Esti hullám|Pályaválasztás|Parti indulás|Tengeri üzem|Öbölmentés|Egészségügyi kitérő|VFR áthaladás|Örvényáram|Stadionrepülés|Földrengés|Fogadd a nyugati járatokat|Külsőn leszállás, belsőn indulás|Egyenesen nyugatra SHORE-ig|Északon a tenger felől, délen a tenger felé|Kerüld a helikopter körét|MED szálljon le időben|A VFR útvonal tájékoztató|Tarts térközt HEAVY után|Kerüld az átrepülés körét|Két egymást követő vizsgálat");
        Add("sr","Večernji talas|Izbor pista|Obalski odlazak|Letovi nad morem|Spasavanje u zalivu|Medicinsko preusmerenje|VFR prelaz|Vrtložni trag|Prelet stadiona|Zemljotres|Spusti letove sa zapada|Spoljne za sletanje, unutrašnje za poletanje|Pravo na zapad do SHORE|Sever sa mora, jug ka moru|Izbegni krug helikoptera|Spusti MED na vreme|VFR ruta je informativna|Održi razmak posle HEAVY|Izbegni krug preleta|Dva uzastopna pregleda");
    }
    static void Add(string lang,string phrases){Rows[lang]=Rows[lang].Concat(phrases.Split('|')).ToArray();}
 }
}
