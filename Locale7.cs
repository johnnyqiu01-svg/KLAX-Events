using System.Collections.Generic;
namespace KLAX {
 public sealed partial class Sector {
    static readonly Dictionary<string,string[]> sevenWords=new Dictionary<string,string[]>{
        {"en","Runway debris|Coastal helicopter|From east|From west|Keep clear of the helicopter|Turn too tight|Runway occupied|Sync|Controls|Display|Performance|Other|Refused|Weather|From the Pacific".Split('|')},
        {"zh-Hans","跑道异物|沿海直升机|来自东侧|来自西侧|避让直升机|转弯过急|跑道已占用|同步|操作|显示|性能|其他|拒绝|天气|来自太平洋".Split('|')},
        {"zh-Hant","跑道異物|沿海直升機|來自東側|來自西側|避讓直升機|轉彎過急|跑道已佔用|同步|操作|顯示|效能|其他|拒絕|天氣|來自太平洋".Split('|')},
        {"ja","滑走路の異物|沿岸ヘリ|東から|西から|ヘリを避けてください|旋回が急すぎます|滑走路使用中|同期|操作|表示|性能|その他|拒否|天候|太平洋から".Split('|')},
        {"ko","활주로 이물질|해안 헬기|동쪽에서 진입|서쪽에서 진입|헬기를 피하세요|선회각 초과|활주로 사용 중|동기화|조작|화면|성능|기타|거부|날씨|태평양에서 진입".Split('|')},
        {"de","Fremdkörper auf der Bahn|Küstenhubschrauber|Aus Osten|Aus Westen|Abstand zum Hubschrauber halten|Kurve zu eng|Bahn belegt|Abgleich|Steuerung|Anzeige|Leistung|Sonstiges|Abgelehnt|Wetter|Vom Pazifik".Split('|')},
        {"fr","Débris sur piste|Hélicoptère côtier|Depuis l’est|Depuis l’ouest|Évitez l’hélicoptère|Virage trop serré|Piste occupée|Synchro|Commandes|Affichage|Performances|Autre|Refus|Météo|Depuis le Pacifique".Split('|')},
        {"es","Restos en pista|Helicóptero costero|Desde el este|Desde el oeste|Evita el helicóptero|Giro demasiado cerrado|Pista ocupada|Sincronía|Controles|Pantalla|Rendimiento|Otro|Rechazos|Tiempo|Desde el Pacífico".Split('|')},
        {"pt","Detritos na pista|Helicóptero costeiro|Do leste|Do oeste|Evite o helicóptero|Curva muito fechada|Pista ocupada|Sincronia|Controlos|Ecrã|Desempenho|Outro|Recusas|Tempo|Do Pacífico".Split('|')},
        {"nl","Puin op de baan|Kusthelikopter|Uit het oosten|Uit het westen|Blijf uit de buurt van de helikopter|Bocht te scherp|Baan bezet|Synchronisatie|Besturing|Weergave|Prestaties|Overig|Geweigerd|Weer|Vanaf de Stille Oceaan".Split('|')},
        {"pl","Odłamki na pasie|Śmigłowiec przybrzeżny|Ze wschodu|Z zachodu|Omiń śmigłowiec|Zbyt ostry skręt|Pas zajęty|Synchronizacja|Sterowanie|Obraz|Wydajność|Inne|Odmowy|Pogoda|Od Pacyfiku".Split('|')},
        {"ru","Обломки на ВПП|Береговой вертолёт|С востока|С запада|Облетите вертолёт|Слишком крутой поворот|ВПП занята|Синхронизация|Управление|Экран|Быстродействие|Другое|Отказы|Погода|С Тихого океана".Split('|')},
        {"uk","Уламки на смузі|Прибережний гелікоптер|Зі сходу|Із заходу|Оминіть гелікоптер|Надто крутий поворот|Смуга зайнята|Синхронізація|Керування|Екран|Продуктивність|Інше|Відмови|Погода|З Тихого океану".Split('|')},
        {"tr","Pistte yabancı cisim|Kıyı helikopteri|Doğudan|Batıdan|Helikopterden uzak durun|Dönüş çok dar|Pist dolu|Eşitleme|Kontroller|Görüntü|Performans|Diğer|Ret|Hava|Pasifik üzerinden".Split('|')},
        {"ar","حطام على المدرج|مروحية ساحلية|من الشرق|من الغرب|ابتعد عن المروحية|انعطاف حاد جدا|المدرج مشغول|المزامنة|التحكم|العرض|الأداء|أخرى|الرفض|الطقس|من المحيط الهادئ".Split('|')},
    };
    internal static string Raw7(int key){
        string[] row;
        return (sevenWords.TryGetValue(Ui.Language,out row)?row:sevenWords["en"])[key];
    }
    string V(int key){return Local(Raw7(key));}
 }
}
