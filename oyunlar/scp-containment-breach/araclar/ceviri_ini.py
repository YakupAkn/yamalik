# -*- coding: utf-8 -*-
"""trclues.ini ve trloadingscreens.ini dosyalarini Turkce olarak uretir."""
import io
import os

OUT = r'C:\Users\yakup\AppData\Local\Temp\opencode'

clues = [
    "SCP olarak oynarken farenin sağ tuşuna basarak ses çıkarabilirsiniz.",
    "SCP olarak oynarken bir oyuncuya vurmak için farenin sol tuşuna basmalısınız.",
    "Bu modda sesli sohbet vardır; V tuşunu basılı tutarak konuşabilirsiniz.",
    "Oynamaya başlamadan önce çok oyunculu ayarlarından takma adınızı değiştirmenizi öneririz.",
    "Oynamadan önce talimatları okumanızı öneririz.",
    "Bu modda silahlar vardır; onları \"Breach\" modunda bulabilir ya da konsol ile alabilirsiniz.",
    "Göz kırpmayı, kontrollerde atanmış tuşa basarak denetleyebilirsiniz.",
    "Bir eşyayı başka bir eşyanın üzerine sürükleyerek bazı eşyaları birleştirebilirsiniz.",
    "Eşyaları envanterden dışarı sürükleyerek yere bırakabilirsiniz.",
    "Farenin sağ tuşunu basılı tutarak silahların demir nişangâhını kullanabilirsiniz.",
    "Çok oyunculu oyunlarda telsiz vericisiyle diğer oyuncularla konuşabilirsiniz.",
]

# (baslik, resim, hizala_x, hizala_y, arkaplan_kapali, [metinler])
screens = [
    ("Mobil Görev Güçleri", "mtf.jpg", "center", "center", False, [
        "MGT'ler (genellikle on ila yirmi operatörden oluşan, ancak elliden fazla operatör içeren grupların da görüldüğü) belirli rollere özelleşen ya da belirli durumlara müdahale eden küçük ekiplerdir.",
        "Mobil Görev Gücü E-11 (\"Dokuz Kuyruklu Tilki\"), Sahada-[VERİ GİZLENDİ] tutulan SCP nesnelerinin korunması ve yeniden kontrol altına alınması konusunda yoğun eğitim almış bir Görev Gücüdür.",
        "Görevleri arasında, etkin ve düşmanca tüm SCP örneklerini yeniden kontrol altına alarak kontrol ihlallerini yönetmek, hayatta kalan Vakıf personelini kurtarmak ve asi D-Sınıfı personeli etkisiz hale getirmek bulunur.",
    ]),
    ("Gece Görüş Gözlüğü", "NVG.jpg", "right", "top", True, [
        "Standart gece görüş gözlükleri, elektrik kesintisi durumunda MGT birimlerine verilir.",
        "Bilim insanlarına da verilir, ancak kesinti sırasında tahliyeye odaklanmaları önerilir.",
    ]),
    ("SCP-012", "012.jpg", "right", "top", True, [
        "SCP-012, kuzey İtalya'daki bir mezarın kazısı sırasında Arkeolog K.M. Sandoval tarafından ele geçirilmiştir. \"Golgotha Dağı'nda\" başlıklı el yazması bir nota parçası olan nesne, tamamlanmamış görünmektedir.",
        "Önce bir tür dut ya da doğal boya mürekkebi olduğu düşünülen kırmızı/siyah mürekkebin, daha sonra birden fazla kişiden alınan insan kanı olduğu anlaşılmıştır.",
        "Birden fazla denek notaya erişim izni almıştır. Her durumda denekler, eseri kendi kanlarıyla tamamlamak için kendilerini yaralamış; bunun sonucunda psikoz ve ağır travma belirtileri ortaya çıkmıştır.",
    ]),
    ("SCP-035", "035.jpg", "right", "top", True, [
        "SCP-035, beyaz porselenden yapılmış bir komedi maskesi gibi görünür; ancak zaman zaman trajedi maskesine dönüşür.",
        "SCP-035 bir kişinin yüzüne takıldığında, SCP-035'e ait alternatif bir beyin dalgası düzeni ev sahibinin dalga düzeninin üzerine biner, onu etkisiz hale getirir ve denekte beyin ölümüne yol açar. Denek daha sonra SCP-035'in içinde barındırdığı bilinç olduğunu iddia eder.",
        "Psikolojik analiz, SCP-035'in son derece manipülatif bir yapıya sahip olduğunu ve görüşmecinin ruhsal durumunda ani ve derin değişikliklere yol açabildiğini ortaya koymuştur. SCP-035'in son derece sadist olduğu kanıtlanmış; bazı kişilerin yalnızca sözel ikna ile intihar etmesine neden olmuştur.",
    ]),
    ("SCP-049", "049.jpg", "left", "center", True, [
        "SCP-049 insansı bir görünüme sahiptir; ancak Vakıf, 15-16. yüzyıl Avrupası'ndaki geleneksel Veba Doktoru kıyafetine benzeyen bir giysiyle kaplı olduğundan yüzünü ve bedenini daha ayrıntılı inceleyememektedir.",
        "SCP-049'un dokunuşu insanlar için her zaman ölümcüldür. SCP-049'un el(ler)iyle temasın ardından kurban (bundan sonra SCP-049-2 olarak anılacaktır) [VERİ SİLİNDİ] yaşar ve kısa süre içinde ölür.",
        "SCP-049 daha sonra içinde neşterler, iğne, iplik ve henüz tanımlanamamış bir maddeden birkaç flakon bulunan [VERİ SİLİNDİ]'den yapılmış bir çanta üretir ve SCP-049-2'yi parçalamaya, bedene çeşitli kimyasallar enjekte etmeye başlar.",
        "Yaklaşık 20 dakika sonra SCP-049, SCP-049-2'yi yeniden diker ve tekrar sakinleşir. Birkaç dakika sonra SCP-049-2'nin yaşam belirtileri geri döner ve yeniden canlanmış gibi görünür.",
    ]),
    ("SCP-066", "066.jpg", "center", "center", True, [
        "SCP-066, yaklaşık bir kilogram ağırlığında, özenle örülmüş iplikten amorf bir kütledir.",
        "Olay 066-2'nin (bkz. Olay Raporu 066-2) ardından SCP-066, önceki özellikleriyle hiç bağdaşmayan davranışlar sergilemeye başlamıştır.",
        "SCP-066 artık belirgin bir hareketlilik gösterir ve bir insanla etkileşime girip girmediğine bakılmaksızın, herhangi bir insanın varlığında notalar ve anormal etkiler üretir.",
    ]),
    ("SCP-079", "079.jpg", "center", "center", True, [
        "SCP-079, 1978'de üretilmiş bir Exidy Sorcerer mikrobilgisayarıdır.",
        "SCP-079'un ne zaman bilinç kazandığı bilinmemektedir; ancak yazılımın, donanımının hayal bile edemeyeceği bir noktaya evrildiği bilinmektedir.",
        "Turing testini geçmiştir ve oldukça konuşkandır; ancak üslubu çok kaba ve nefret doludur. Ayrıca kaçmaya yönelik kötücül bir arzu sergiler.",
    ]),
    ("SCP-096", "096.png", "right", "bottom", True, [
        "SCP-096 normalde son derece uysaldır; hücresinin içindeki basınç sensörleri, günün çoğunu doğu duvarı boyunca volta atarak geçirdiğini göstermektedir.",
        "Ancak biri SCP-096'nın yüzünü gördüğünde — ister doğrudan, ister video kaydıyla, hatta fotoğrafla olsun — SCP-096 belirgin bir duygusal sıkıntı evresine girer.",
        "İlk bakıştan yaklaşık bir-iki dakika sonra SCP-096, yüzünü gören kişiye doğru koşmaya başlar.",
    ]),
    ("SCP-106", "106.jpg", "right", "bottom", False, [
        "SCP-106, ileri derecede çürümüş bir görünüme sahip, yaşlı bir insansı gibi görünür. Bu görünüm değişebilir, ancak \"çürük\" niteliği her biçimde gözlemlenir.",
        "SCP-106 dokunduğu tüm katı maddelerde bir \"aşınma\" etkisine yol açar ve temastan birkaç saniye sonra maddelerde fiziksel bir bozulma başlatır. Bu; maddelerin paslanması, çürümesi ve çatlaması ile SCP-106'yı kaplayan maddeye benzer siyah, balçık benzeri bir oluşum olarak gözlemlenir.",
        "SCP-106 katı maddelerin içinden geçebilir; avını kendine ait olduğu varsayılan \"cepten boyuta\" çekerek yakalar ve öldürür.",
    ]),
    ("SCP-173", "173.jpg", "left", "bottom", False, [
        "SCP-173, beton ve inşaat demirinden, Krylon marka sprey boya izleriyle yapılmıştır. Canlıdır ve son derece düşmancadır.",
        "Nesne, doğrudan görüş hattı içindeyken hareket edemez. Görüş hattı hiçbir zaman SCP-173 ile kesilmemelidir. Kabın içine girmekle görevlendirilen personel, göz kırpmadan önce birbirlerini uyarmakla yükümlüdür.",
    ]),
    ("SCP-205", "205.jpg", "right", "bottom", True, [
        "SCP-205, fotoğrafçılıkta kullanılan bir çift projektör lambasıdır. Her lambanın yaydığı ışık, SCP-205'e özgü bir biçimde davranır ve beyaz renkli olmayan tüm yüzeylerin içinden tamamen geçer.",
        "Işık herhangi bir maddenin içinden kesintisiz geçerse — yani başka türlü hiçbir gölge düşürmezse — her lamba, 52 numaralı Odadaki projeksiyon perdesi gibi düz beyaz bir yüzeyde tanımlanamayan genç bir kadının gölgesini gösterir.",
    ]),
    ("SCP-294", "294.jpg", "center", "bottom", True, [
        "SCP-294 nesnesi standart bir kahve otomatı gibi görünür; tek belirgin farkı, İngilizce QWERTY klavyeye karşılık gelen tuşlara sahip bir dokunmatik giriş panelidir.",
        "Dokunmatik panelden herhangi bir sıvının adı girildiğinde standart 12 onsluk bir kâğıt bardak yerleştirilir ve belirtilen sıvı doldurulur.",
        "Başlangıçta doksan yedi test çalışması yapılmış (su, kahve, bira ve gazoz taleplerinin yanı sıra sülfürik asit, cam temizleme suyu ve motor yağı gibi tüketilemez sıvılar ile nitrojen, demir ve cam gibi normalde sıvı halde bulunmayan maddeler dâhil) ve her biri başarıyla sonuçlanmıştır.",
    ]),
    ("SCP-372", "372.jpg", "left", "bottom", True, [
        "SCP-372, cinsi bilinmeyen, baştan kuyruğa yaklaşık 2 metre uzunluğunda ve yaklaşık 45 kilogram ağırlığında bir canlıdır. Sekiz çift dar uzuvlu, uzun ve ince bir bedene sahiptir.",
        "SCP-372 çevresindeki her canlının hareketlerini önceden kestirmeyi öğrenmiş ve bu tekniği, kendisini arayan kişinin başının arkasına ya da kör noktalarından birine saklanmak için kullanır.",
        "Bir kontrol ihlali durumunda tüm personel, gözlerinin ucuyla gördükleri kısa titrek hareketleri bildirmeye teşvik edilir.",
    ]),
    ("SCP-427", "427.jpg", "center", "bottom", True, [
        "SCP-427, cilalı gümüş bir malzemeden yapılmış, küçük, küre biçimli, özenle oyulmuş bir madalyondur. Süslemeli oymaların herhangi bir işlevi olduğu görünmemektedir.",
        "SCP-427, bir SCP-500 hapının SCP-914'ün Giriş Kabinine konup \"İnce\" ayarında işlenmesiyle oluşturulmuştur. Kapalıyken olağandışı bir etkinlik göstermez. SCP-427 açılıp biyolojik dokuya maruz bırakıldığında, hücresel hasarı hızla yeniler ve bir şekilde istilacı bileşikleri ya da enfeksiyonları temizleyebilir.",
        "Ancak uzun süreli maruz kalma ciddi bir sağlık tehlikesi yaratır. Madalyon hasarı iyileştirdikçe bedenin doğal sistemlerini en iyileştirir. Cihaza toplamda bir saatten uzun süre maruz kalan D-Sınıfı personel, şekilsiz bir doku kütlesine dönüşmeye başlamıştır.",
        "SCP-427'nin oluşturduğu \"Et Canavarları\" son derece saldırgandır; gördükleri her personele ölümcül sonuçlarla saldırırlar. Bilinen silahların çoğuna karşı son derece dirençlidirler.",
    ]),
    ("SCP-500", "500.jpg", "right", "bottom", False, [
        "SCP-500, yazıldığı sırada kırk yedi (47) kırmızı hap içeren küçük bir plastik kutudur.",
        "Ağızdan alınan bir hap, denekteki tüm hastalıkları iki saat içinde etkili biçimde iyileştirir; kesin süre, deneğin rahatsızlıklarının ciddiyetine ve sayısına bağlıdır.",
        "Kapsamlı denemelere rağmen, hapların etkin maddesi olduğu düşünülen şeyin daha fazlasını sentezleme girişimlerinin tümü başarısız olmuştur.",
    ]),
    ("SCP-513", "513.jpg", "center", "center", True, [
        "SCP-513, dikkat çekici olmayan, paslı bir inek çıngırağıdır. Yüzeyinde aşırı korozyon nedeniyle görünür hiçbir iz ya da oyma yoktur.",
        "SCP-513'ün ürettiği herhangi bir sese maruz kaldıktan yaklaşık bir saat sonra, maruz kalan kişiler SCP-513-1 olarak adlandırılan bir varlığı görmeye başlar.",
        "Şimdiye kadarki tüm sorgular, SCP-513-1'in anormal derecede büyük ellere sahip, uzun ve bir deri bir kemik kalmış bir insansı olduğunu göstermektedir.",
    ]),
    ("SCP-682", "682.jpg", "right", "bottom", False, [
        "SCP-682, kökeni bilinmeyen, büyük, belli belirsiz sürüngen benzeri bir canlıdır. Tüm yaşama karşı bir nefret beslediği görülmektedir; bu, kontrol altında tutulduğu sıradaki birçok görüşmede dile getirilmiştir.",
        "SCP-682'nin her zaman son derece yüksek güç, hız ve reflekse sahip olduğu gözlemlenmiştir; ancak kesin düzeyler biçimine göre değişir. SCP-682'nin yenilenme yeteneği ve dayanıklılığı şaşırtıcıdır; bedeninin %87'si yok edilmiş ya da çürümüş haldeyken hareket ettiği ve konuştuğu görülmüştür.",
        "SCP-682 mümkün olan en kısa sürede yok edilmelidir.",
    ]),
    ("SCP-714", "714.jpg", "center", "center", True, [
        "Görünüşte yeşim taşından bir yüzükten başka bir şey olmayan SCP-714'ün, kendisine dokunan herkesin parmağına tam oturacak biçimde büyüyüp küçülebildiği gösterilmiştir; ancak bu, özelliklerinin en önemsizi.",
        "SCP-714'ü takmanın birkaç önemli etkisi vardır; bunlar arasında bitkinlik, dinlenme/uyuma dürtüsü, yavaşlamış tepkiler ve azalmış zihinsel kapasite bulunur.",
        "SCP-714 takanlar, çeşitli kimyasallara karşı artmış tolerans ve memetik ile zihinsel etkilere karşı anormal derecede yüksek dayanıklılık gösterir.",
    ]),
    ("SCP-860", "860.jpg", "center", "center", True, [
        "SCP-860, dikkat çekici olmayan bir biçime sahip koyu mavi bir anahtardır.",
        "Görünüşte rastgele zaman aralıklarında anahtarın ağzında bir dizi sayı belirir. Bunların daha sonra UTM koordinatları olduğu anlaşılmıştır.",
        "SCP-860, verilen koordinatların bulunduğu bölgede anahtar gerektiren her türlü geleneksel kapı kilidine uyar ve onu açar.",
        "SCP-860 bir kapıyı açmak için kullanıldığında kapı her zamanki hedefine açılmaz. Bunun yerine, SCP-860-1 olarak adlandırılan küçük bir orman açıklığına açılır.",
    ]),
    ("SCP-895", "895.jpg", "center", "bottom", True, [
        "SCP-895, [GİZLENDİ] Cenaze İşleri'nden alınmış, özenle oyulmuş bir meşe tabuttur.",
        "SCP-895, 50 metre yakınındaki video ve fotoğraf gözetim ekipmanlarında, kameranın SCP-895'e yakınlığına bağlı olarak değişen süre ve düzenlilikte, canlı ve rahatsız edici halüsinasyonlara benzer bozulmalara yol açar.",
        "SCP-895'ten 5 metre mesafe içinde kaydedilen görüntüler, çoğu denekte ciddi psikolojik travma ve histeriye neden olabilir.",
    ]),
    ("SCP-914", "914.jpg", "center", "bottom", True, [
        "SCP-914, birkaç ton ağırlığında ve on sekiz metrekarelik bir alanı kaplayan, vida dişlileri, kayışlar, makaralar, dişliler, yaylar ve diğer saat mekanizmalarından oluşan büyük bir saat mekanizması cihazıdır.",
        "Bir nesne Giriş Kabinine yerleştirilip anahtar kurulduğunda SCP-914 nesneyi \"arıtır\". Bu süreçte hiçbir enerji kaybolmaz ve nesne, 914'ün ön panelinde belirtilen ayara göre arıtılır.",
        "SCP-914'e hiçbir zaman organik madde sokulmamalıdır.",
    ]),
    ("SCP-939", "939.jpg", "left", "top", True, [
        "SCP-939, troglobitik canlılara benzer biçimde çeşitli sistemlerinde körelme gösteren, sıcakkanlı, sürü hâlinde avlanan yırtıcılardır. SCP-939 dik durduğunda ortalama 2,2 metre boyundadır ve ortalama 250 kg ağırlığındadır; ancak ağırlık büyük ölçüde değişkendir.",
        "SCP-939'un avını cezbetmek için başvurduğu başlıca yöntem, önceki kurbanların sesleriyle insan konuşmasını taklit etmektir; ancak diğer türlerin taklidi ve etkin gece avları da belgelenmiştir.",
        "Av genellikle kafatasına ya da boyuna tek bir ısırıkla öldürülür; ısırık kuvvetleri 35 MPa'nın üzerinde ölçülmüştür.",
    ]),
    ("SCP-966", "966.jpg", "left", "bottom", True, [
        "SCP-966 yalnızca 700 nm ile yaklaşık 900 nm arasındaki dalga boylarında görülebilir. Bu, mevcut durumlarından bağımsız olarak SCP-966'nın tüm dokuları için geçerlidir.",
        "Avlanma yöntemleri, önceden bilinmeyen bir tür dalganın tek bir patlamasını yayarak etkilenen canlının NREM ve REM uyku evrelerinin herhangi birine girme yeteneğini kalıcı olarak engellemektir. Kısa uyku (mikro uyku) yeteneği de kaybolur.",
        "Kurbanlarını uykudan mahrum bıraktıktan sonra SCP-966, dinlenme eksikliği onu etkisiz hale getirene kadar avını takip eder. Bu noktada SCP-966 onu tüketmeye başlar.",
    ]),
    ("SCP-970", "970.jpg", "center", "center", True, [
        "SCP-970, bir dizi odanın kendi içinde döngü oluşturduğu uzamsal bir olgudur. Bulunan tüm durumlarda bu, duvarlarda düz bir çizgi hâlinde beliren bir dizi kapı aracılığıyla gerçekleşir; öyle ki ileri doğru yürüyüp başlangıç konumuna varılabilir.",
        "Odalardaki değişiklik komşu odaları ve katları etkilemez. Bu olgunun ortaya çıkışı için henüz bilinen bir açıklama yoktur.",
        "SCP-970 olgusunun ilk keşfinden bu yana, bu olgunun başka örnekleri de bulunmuştur; bunların [VERİ GİZLENDİ]% kadarı 19. Sektörün 800 kilometrelik yarıçapı içindedir.",
    ]),
    ("SCP-1025", "1025.jpg", "right", "bottom", False, [
        "SCP-1025, yaklaşık 1.500 sayfalık, ciltli bir kitaptır. Ön kapağında ve sırtında \"Yaygın Hastalıklar Ansiklopedisi\" başlığı yer alır.",
        "Aynı başlık ve yayıncıya sahip başka bir kopyası bulunmamış, yayıncıya dair hiçbir kayıt da mevcut değildir.",
        "Kitabın okuyucuları, hakkında okudukları herhangi bir hastalığın belirtilerini sergiliyor gibi görünür. Etkinin ortaya çıkması _ ile __ saat arasında sürebilir.",
    ]),
    ("SCP-1123", "1123.jpg", "center", "center", True, [
        "SCP-1123, alt çenesi ve tüm dişleri eksik bir insan kafatasıdır. Ön kemiğin (squama frontalis) dış yüzeyinde, insan kanıyla yazılmış ve \"Hatırla\" anlamına gelen modern Khmer yazısı bulunur.",
        "Genetik testler, hem kafatasının hem de kanın aynı kişiye ait olduğunu doğrular. Khmer yazısı büyük ölçüde solmuştur ve çoğu deneğe 5 metreden uzak mesafede görünmez.",
        "Nesneye 1 metre ya da daha yakın olan denekler, kanın \"hâlâ ıslakmış\" gibi taze olduğunu ve kokular, sesler ile dokunsal tepkiler dâhil başka anormal duyusal olgular bildirir.",
    ]),
    ("SCP-1162", "1162.jpg", "center", "center", True, [
        "SCP-1162, şu anda Sahada-[VERİ GİZLENDİ]'deki bir briket duvarda bir deliktir.",
        "SCP-1162, bilinçli bir varlık deliğe elini uzattığında etkinleşir; bu noktada parmakları SCP-1162'nin mevcut konumuna benzer his veren katı bir yüzeye değer ve delikten geçecek kadar küçük bir nesne bulur.",
        "Bu nesneler, her durumda kullanıcının kaybettiği ya da hayatının bir noktasında aradığı bir şey olarak tanınmıştır.",
    ]),
    ("SCP-1499", "1499.jpg", "right", "bottom", True, [
        "SCP-1499, bir Sovyet GP-5 gaz maskesidir. Nesne üzerinde yapılan sızdırmazlık testi, nesnenin özgün işlevini koruduğunu göstermektedir.",
        "SCP-1499'un anormal etkileri, bir insanın SCP-1499'u başına takmasıyla etkinleşir. SCP-1499 deneğin başına tam olarak oturduktan yaklaşık bir saniye sonra denek görünmez olur ve artık algılanamaz.",
        "SCP-1499'u taktıktan sonra denekler, takmadan önce bulundukları ortamdan tamamen farklı bir çevre bildirir.",
    ]),
    ("Kaos İsyanı", "chaos.jpg", "left", "bottom", True, [
        "Kaos İsyanı, 1924'te birkaç son derece faydalı SCP ile firar eden asi bir hücre tarafından kurulmuş, Vakıf'tan ayrılan bir gruptur.",
        "İsyanın ana üssü ve liderleri bilinmemektedir. Bu örgüt doğrudan Vakıf'a düşmandır ve SCP yüzünden birkaç kez çatışmaya girmiştir.",
        "Personel, olası baskınlar, terör girişimleri ve İsyandan gelen casuslar konusunda bilgilendirilir ve diğer personelin tuhaf davranışlarını komutanlığa bildirmekle yükümlüdür.",
    ]),
    ("D-Sınıfı Personel", "classd.jpg", "right", "bottom", False, [
        "D-Sınıfı personel, Keter seviyesindeki nesneleri ele almak için görevlendirilen personeldir.",
        "D-Sınıfı personel cezaevi mahkûmları arasından toplanır. Hüküm giymiş kişiler tercih edilir; zorunlu durumlarda, masum kişilerin ya da daha hafif suçlardan tutuklananların toplanmasına izin veren 12. Protokol onaylanabilir.",
        "Tüm D-Sınıfı personel her ayın ilk günü infaz edilmelidir ve yerlerine hazır yeni bir personel bulunmalıdır.",
    ]),
    ("CWM", "cwm.jpg", "right", "bottom", True, []),
    ("SCP Vakıfı", "foundationlogo.jpg", "left", "top", False, [
        "SCP Vakıfı, anormal eserlerin ve yaşam formlarının kontrol altında tutulmasına ve araştırılmasına adanmış bir örgüttür.",
        "\"SCP\", \"Özel Kontrol Prosedürleri\" (ve Vakıf'ın resmî sloganı olan \"Güvence Altına Al, Kontrol Et, Koru\") anlamına gelir — bu da Vakıf'ın eylemlerinin hem hedeflerini hem de yöntemlerini özetler.",
    ]),
]

clues_path = os.path.join(OUT, 'trclues.ini')
with io.open(clues_path, 'w', encoding='cp1254', newline='\r\n') as f:
    f.write('\r\n'.join(clues) + '\r\n')

ls_path = os.path.join(OUT, 'trloadingscreens.ini')
lines = []
for baslik, resim, ax, ay, arkaplan, metinler in screens:
    lines.append('[%s]' % baslik)
    lines.append('image path = %s' % resim)
    lines.append('align x = %s' % ax)
    lines.append('align y = %s' % ay)
    if arkaplan:
        lines.append('disablebackground = true')
    for i, m in enumerate(metinler, 1):
        lines.append('text%d = %s' % (i, m))
    lines.append('')

with io.open(ls_path, 'w', encoding='cp1254', newline='\r\n') as f:
    f.write('\r\n'.join(lines))

print('trclues.ini', os.path.getsize(clues_path), 'bayt,', len(clues), 'satir')
print('trloadingscreens.ini', os.path.getsize(ls_path), 'bayt,', len(screens), 'giris')
