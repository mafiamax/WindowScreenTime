# Windows Screen Time - Sürüm Notları

Bu dosya her sürümde yapılan değişiklikleri listeler. GitHub'daki sürüm notları ve uygulama içindeki
güncelleme penceresi bu dosyadan otomatik olarak üretilir.

Yazım kuralları:
- Her sürüm `## Sürüm X.Y.Z (gün Ay yıl)` başlığıyla başlar; en yeni sürüm en üstte yer alır.
- Başlıktaki sürüm, `WindowScreenTime.csproj` içindeki `<Version>` ve yayın etiketi (`vX.Y.Z`) ile aynı olmalıdır.
- Maddeler kısa, kullanıcının anlayacağı dilde ve `- ` ile yazılır.
- Henüz yayınlanmamış değişiklikler `## Sürüm 1.5.2 (2 Aralık 2026)` başlığı altında toplanır; yayından önce bu başlık
  yeni sürüm numarasıyla değiştirilir.

---

## Sürüm 1.6.0 (16 Aralık 2026)

Yenilikler:
- Ayarlar → Genel bölümüne "Hafta sonlarını ortalamaya katma" seçeneği eklendi. İşaretlenirse Cumartesi ve Pazar günleri günlük ortalamalara katılmıyor; hafta sonu kısa süreli açılışlar artık hafta içi ortalamasını düşürmüyor. Bu günler tabloda, grafikte ve toplam sürelerde görünmeye devam ediyor. Seçenek açıkken ortalamaların yanında "hafta içi" yazıyor
- Ortalama kartının üzerine gelince ortalamanın kaç günden hesaplandığı görünüyor

Düzeltmeler:
- Henüz bitmemiş olan bugün artık ortalamalara katılmıyor; gün içinde ortalama yanıltıcı şekilde düşük görünmüyor. Henüz geçmiş gün yoksa (ör. yeni kurulumda) bugün kullanılmaya devam ediyor
- "Son 7 gün" ortalaması artık bugünden önceki tam bir haftadan (7 gün; hafta içi seçeneği açıkken 5 iş günü) hesaplanıyor

---

## Sürüm 1.5.3 (10 Aralık 2026)

Yenilikler:
- Tanılama günlüğü: ekranın kapanıp açılması, kilitleme, uyku, Boşta'ya geçiş ve Aktif'e dönüş gibi olaylar saatleriyle kaydediliyor. Böylece bir sürenin neden Boşta veya Uykuda sayıldığı sonradan görülebiliyor. Günlük, Ayarlar penceresindeki "Tanılama Günlüğünü Aç" düğmesiyle açılıyor; yalnızca bu olaylar olduğunda yazıldığı için diskte çok az yer kaplıyor

---

## Sürüm 1.5.2 (2 Aralık 2026)

Düzeltmeler:
- Günlük Geçmiş tablosunda sütun başlığına tıklayınca sıralama artık doğru: tarihler takvim sırasıyla, süreler ve saatler gerçek değerleriyle sıralanıyor ("45 dk" artık "2 sa 10 dk"dan büyük sayılmıyor). Seçilen sıralama tablo yenilendiğinde de korunuyor
- "Verileri Geri Yükle" düğmesinin açıklaması güncellendi (bugün için yedekteki süre daha uzunsa o kullanılır)

İyileştirmeler:
- Tema, boşta süresi, mola veya hedef değiştirilince Başlangıç klasöründeki kısayola artık gereksiz yere dokunulmuyor; kısayol yalnızca "Windows ile başlat" değişince yazılıyor
- Ayarlar dosyası da önce geçici dosyaya yazılıp sonra yerine konuyor; ani kapanmada ayarlar bozulmuyor
- Kaldırma sırasında kurulum klasörünün silinmesi daha güvenilir

---

## Sürüm 1.5.1 (29 Kasım 2026)

İyileştirmeler:
- Uygulamanın adı her yerde arayüzdeki gibi "Windows Screen Time" olarak görünüyor: masaüstü ve Başlat menüsü kısayolları, Ayarlar → Uygulamalar listesi, saatin yanındaki simgenin ipucu, Görev Yöneticisi, bildirimler ve kurulum sihirbazı. Güncellemede eski adlı kısayollar kendiliğinden silinir; geçmiş ve ayarlar aynen korunur

Düzeltmeler:
- Grafikte seçili olan "Son 7/14/30 Gün" düğmesinin (ve geri yükleme onayındaki "Devam" düğmesinin) üzerine gelince yazı artık okunur kalıyor; düğme mavi görünümünü koruyor

---

## Sürüm 1.5.0 (27 Kasım 2026)

Yenilikler:
- Ayarlar penceresi: Windows ile başlat, boşta sayma süresi, mola hatırlatıcısı, günlük hedef ve tema artık ana pencerenin üstündeki "Ayarlar" düğmesiyle (veya sistem tepsisi menüsünden) açılan ayrı bir pencerede. Ana pencerenin alt çubuğunda geçerli ayarların kısa özeti görünüyor
- Verileri Yedekle: kullanım geçmişi ve tüm ayarlar, seçilen konuma tek bir yedek dosyası olarak kaydediliyor (başka bilgisayara taşımaya uygun)
- Verileri Geri Yükle: yedek dosyasındaki günler mevcut geçmişe ekleniyor; zaten kaydı olan geçmiş günlere dokunulmuyor. Bugün için yedekteki süre daha uzunsa o kullanılıyor (süreler toplanmaz, iki kez sayılmaz). İstenirse ayarlar da yedekten alınabiliyor. İşlemden önce mevcut veriler otomatik olarak yedekleniyor
- "Geçmişi Sıfırla" artık silmeden önce geçmişi ve ayarları "Verileri Yedekle" ile aynı biçimde yedekliyor; sıfırlama, Ayarlar → "Verileri Geri Yükle" ile o günün verisi dahil geri alınabiliyor

İyileştirmeler:
- "Ayarlar" düğmesinde dişli çark, "Hakkında" düğmesinde bilgi (i) simgesi
- Gereksiz "Tepsiye Küçült" düğmesi kaldırıldı; pencerenin X düğmesi aynı işi yapıyor (takip sistem tepsisinde devam eder)

Kaldırılanlar:
- "Olay Günlüğünü Tara" özelliği kaldırıldı. Windows Olay Günlüğü kilitli, ekranı kapalı veya boşta geçen zamanı ayırt edemediği için aktarılan günlerin aktif süreleri yüksek çıkıyor ve ortalamaları bozuyordu; uygulama artık yalnızca kendi ölçtüğü verileri kullanıyor. Mevcut kayıtlarınız olduğu gibi korunur
- CSV dosyasındaki "Kaynak" sütunu kaldırıldı (tüm kayıtlar artık uygulamanın kendi ölçümü)

---

## Sürüm 1.4.0 (24 Kasım 2026)

Yenilikler:
- Mola hatırlatıcısı sistem tepsisi menüsünden 1 saatliğine veya gün sonuna kadar susturulabiliyor (ör. toplantı veya ekran paylaşımı sırasında); susturma istenince kaldırılabiliyor
- Günlük hedef: alt çubuktan bir günlük kullanım hedefi (4–12 saat) seçilebiliyor. Bugünkü aktif süre hedefe ulaşınca günde bir kez bildirim gösteriliyor, grafikte yeşil hedef çizgisi çiziliyor ve bugünkü kartta hedefin yüzde kaçına ulaşıldığı yazıyor
- Günlük Geçmiş tablosunda dönem seçici: son 30 günün yanında kayıtlı her ay ayrı ayrı görüntülenebiliyor; seçilen dönemin toplam ve günlük ortalama aktif süresi tablonun üstünde yazıyor

İyileştirmeler:
- Uygulama arka planda çalışırken masaüstü veya Başlat menüsü kısayoluna tıklamak artık pencereyi doğrudan öne getiriyor ("zaten çalışıyor" uyarısı çıkmıyor)
- Günlük Geçmiş tablosunda aşağı kaydırırken tablo artık her birkaç saniyede bir en üste atlamıyor, seçili satır da kaybolmuyor
- Kurulum ve kaldırma sırasında açık olan uygulama artık düzgün kapatılıyor; son dakikaların kullanım süresi kaybolmuyor ve saatin yanında hayalet simge kalmıyor
- Kurulum sihirbazı masaüstü ve Başlat menüsü kısayollarını, antivirüs programlarının daha az şüphelendiği Windows'un kendi yöntemiyle oluşturuyor

---

## Sürüm 1.3.0 (24 Kasım 2026)

Yenilikler:
- "Geçmişi Sıfırla" düğmesi: bugün dahil tüm kayıtlı günleri silip sayaçları sıfırdan başlatır (temiz başlangıç). Silmeden önce onay sorulur, eski geçmiş veri klasörüne yedeklenir ve ayarlar korunur

---

## Sürüm 1.2.2 (22 Kasım 2026)

Düzeltmeler:
- Windows ile otomatik başlarken ekranda bir anlığına açılıp kapanan komut penceresi artık görünmüyor (mevcut ayar güncellemeyle kendiliğinden yeni yönteme geçer)

---

## Sürüm 1.2.1 (18 Kasım 2026)

Düzeltmeler:
- Kurulum sihirbazında sürüm numarası artık doğru gösteriliyor (eskiden hep v1.0.0 yazıyordu)
- Kurulum sihirbazında İptal ve Kurulumu Başlat düğmelerinin üzerine gelince yazılar okunur kalıyor

---

## Sürüm 1.2.0 (18 Kasım 2026)

Yenilikler:
- Mola hatırlatıcısı: kesintisiz çalışma süresi dolunca sistem tepsisinden bildirim (30-120 dk veya kapalı)
- Geçmişi CSV olarak dışa aktarma (Excel'de doğrudan açılır)
- Grafikte Aktif, Boşta ve Uykuda süreleri üç renkle birlikte gösteriliyor
- Açık tema eklendi; Koyu, Açık veya Windows temasına uyan Sistem seçeneği
- Güncelleme penceresindeki sürüm notları artık düz ve okunaklı metin olarak gösteriliyor

---

## Sürüm 1.1.0 (16 Kasım 2026)

Yenilikler:
- Hakkında penceresi (künye, güncelleme kontrolü, veri klasörü)
- İlk Açılış saatinin 00:00 görünmesi düzeltildi
- Kilit ekranı ve uyku süreleri daha doğru ölçülüyor
- Olay Günlüğü taraması artık mevcut verilerin üzerine yazmıyor
- Güncellemeler SHA-256 ile doğrulanıyor

---

## Sürüm 1.0.0 (16 Kasım 2026)

İlk sürüm:
- Aktif, boşta ve uykuda geçen sürelerin sistem tepsisinden takibi
- Günlük özet kartları, 7/14/30 günlük grafik ve geçmiş tablosu
- Windows Olay Günlüğü'nden geçmiş günlerin aktarılması
- Kurulum sihirbazı ve GitHub üzerinden güncelleme kontrolü
