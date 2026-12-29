# LEVYPC

LEVYPC; ASP.NET Core MVC mimarisiyle geliştirilmiş, masaüstü bilgisayar bileşenlerini ve hazır sistemleri listeleyen bir e-ticaret demo uygulamasıdır. Kullanıcılar ürün arayabilir, kategoriye göre filtreleyebilir, sepet oluşturabilir, sipariş verebilir ve profillerini güncelleyebilir. Yönetici kullanıcıları ürün, stok, kullanıcı yetkileri ve siparişleri yönetebilir.

> Bu uygulama eğitim ve demo amaçlıdır. Kart ödeme işlemi gerçek bir ödeme sağlayıcısına gönderilmez; girilen kart verileri sadece doğrulanır ve siparişte yalnızca son dört rakam saklanır.

## İçindekiler

- [Özellikler](#özellikler)
- [Teknoloji ve Mimari](#teknoloji-ve-mimari)
- [Proje Dizini](#proje-dizini)
- [Kurulum](#kurulum)
- [Çalıştırma](#çalıştırma)
- [Giriş ve Yetkilendirme](#giriş-ve-yetkilendirme)
- [Temel Kullanıcı Akışları](#temel-kullanıcı-akışları)
- [Veri Saklama](#veri-saklama)
- [Rotalar](#rotalar)
- [Stok ve Rezervasyon Kuralları](#stok-ve-rezervasyon-kuralları)
- [Güvenlik Önlemleri](#güvenlik-önlemleri)
- [Geliştirme ve Bakım](#geliştirme-ve-bakım)
- [Algoritma Akışları](#algoritma-akışları)

## Özellikler

### Mağaza

- Hazır sistemler ve bilgisayar parçalarını listeleme
- Ürün adı veya açıklamada canlı arama
- Ürünleri sekiz kategori arasında filtreleme
- Ürün kartlarında anlık stok gösterimi
- Listeleme sıralaması: hazır sistemler önce, ardından kategori ve ürün adı

### Sepet

- Oturum tabanlı sepet
- Ürün ekleme ve adet güncelleme
- İki saatlik stok rezervasyonu
- Rezervasyon süresi dolunca stokların otomatik iade edilmesi
- Sepet ve ödeme ekranlarında stok tutarlılığı kontrolü

### Hesap ve Profil

- Ad soyad ve şifre ile müşteri girişi
- E-posta ile kayıt
- ASP.NET Core Identity `PasswordHasher` ile parola hashleme
- Profilde ad, e-posta ve şifre güncelleme
- E-posta değiştiğinde sipariş kayıtlarındaki müşteri e-postasını senkronlama
- Çıkış ve oturum sonlandırma

### Ödeme

- Kapıda ödeme seçeneği
- Demo kart ödeme seçeneği
- Teslimat adresi doğrulaması
- Kart sahibi, 16 haneli kart, AA/YY son kullanma tarihi ve 3 haneli CVC doğrulaması
- Sipariş numarası, satır bazlı ürün, adet, birim fiyat ve toplam oluşturma

### Darboğaz Testi

- İşlemci ve ekran kartı performans puanlarını karşılaştırma
- Fark yüzdesini hesaplama
- Düşük puanlı bileşeni sınırlayıcı bileşen olarak belirleme
- Bellek, depolama, anakart, güç kaynağı ve soğutma seçimlerini göstermek için kategori filtreleri

### Yönetim Paneli

- Müşteri, yönetici, sipariş ve ürün listelerini görüntüleme
- Yeni ürün ekleme
- Ürün görseli yükleme
- Ürün stoğu ekleme
- Kritik stok uyarıları; stok adedi 3'ten küçük ürünler
- Ürünü 1 gün süresince çöp kutusuna taşıma
- Çöp kutusundan ürün geri yükleme
- Süresi dolmuş veya kullanıcı tarafından seçilen ürünleri kalıcı silme
- Yeni yönetici hesabı oluşturma
- Müşteri yetkisini müşteri veya yönetici olarak değiştirme
- Son 500 yönetici işlemini denetim kaydında tutma

## Teknoloji ve Mimari

| Katman | Teknoloji |
| --- | --- |
| Platform | ASP.NET Core MVC |
| Dil | C# |
| Hedef | .NET 11 |
| Arayüz | Razor View Engine, HTML, CSS, JavaScript |
| Oturum | ASP.NET Core Distributed Memory Cache + Session |
| Kimlik doğrulama | Cookie Authentication |
| Veri erişimi | JSON dosyaları ve uygulama içi servisler |
| Resim depolama | `wwwroot/uploads/products` |
| Diyagramlar | Mermaid |

Uygulama standart MVC katmanlarını kullanır:

- **Controllers:** HTTP rotalarını, doğrulamayı ve yönlendirmeleri yönetir.
- **Models:** View modellerini, ürünleri, sepet satırlarını, siparişleri ve hesapları temsil eder.
- **Views:** Razor ile kullanıcı arayüzünü oluşturur.
- **Services:** Ürün, stok, hesap, rezervasyon, sipariş ve denetim işlerini yürütür.
- **App_Data:** Kalıcı JSON verilerinin bulunduğu klasördür.
- **wwwroot:** Statik CSS, JavaScript ve ürün görsellerini barındırır.

`StoreService` ve `AccountService` singleton olarak kaydedilmiştir. Paylaşılan listelere erişim `lock` nesneleriyle korunur. JSON dosyaları geçici `.tmp` dosyasına yazılıp atomik dosya taşıma işlemiyle güncellenir.

## Proje Dizini

```text
Pt_proje/
├── Controllers/
│   ├── AdminController.cs
│   ├── DarbogazController.cs
│   ├── HesapController.cs
│   ├── HomeController.cs
│   └── SepetController.cs
├── Models/
│   ├── AccountViewModels.cs
│   ├── CartViewModel.cs
│   ├── CheckoutViewModel.cs
│   ├── ErrorViewModel.cs
│   └── Product.cs
├── Services/
│   ├── AccountService.cs
│   ├── AdminAuditService.cs
│   ├── ProductOrdering.cs
│   ├── StoreMaintenanceService.cs
│   └── StoreService.cs
├── Views/
│   ├── Admin/
│   ├── Darbogaz/
│   ├── Hesap/
│   ├── Home/
│   ├── Sepet/
│   └── Shared/
├── App_Data/
│   ├── accounts.json
│   ├── admin-accounts.json
│   ├── admin-audit.json
│   ├── store.json
│   └── product-image-sources.json
├── wwwroot/
│   ├── css/
│   ├── images/
│   ├── js/
│   └── uploads/products/
├── Program.cs
├── MvcProjem.csproj
└── appsettings.json
```

## Kurulum

### Gereksinimler

- .NET 11 SDK
- Windows, Linux veya macOS
- Modern bir tarayıcı

### Bağımlılıkları yükleme ve derleme

Proje kök dizininde:

```powershell
dotnet restore
dotnet build
```

`MvcProjem.csproj` dosyası hedef olarak `net11.0` kullanır.

## Çalıştırma

Geliştirme profili ile çalıştırmak için:

```powershell
dotnet run --launch-profile http
```

Alternatif olarak:

```powershell
dotnet run
```

Varsayılan geliştirme adresleri `launchSettings.json` dosyasından gelir:

- HTTP: `http://localhost:5202`
- HTTPS: `https://localhost:7023`

HTTP profili tarayıcıyı otomatik açar.

## Giriş ve Yetkilendirme

### Geliştirme yöneticisi

`Properties/launchSettings.json` içinde geliştirme ortamına ait örnek yönetici bilgileri tanımlıdır:

- Kullanıcı adı: `admin`
- Şifre: `admin123`

Bu bilgiler yalnızca geliştirme ortamı içindir. Üretim veya paylaşılan sunucuya açılmadan önce ortam değişkenleri veya güvenli bir secret yönetimi kullanılmalıdır:

```text
Admin__Username=<güvenli-kullanici-adi>
Admin__Password=<güvenli-sifre>
```

Müşteri girişinde kullanıcı adı olarak ad soyad, parola olarak hesap parolası kullanılır. Yönetici işlemleri `[Authorize(Roles = "Admin")]` kontrolüyle korunur.

Müşteri hesabına da yönetici rolü verilebilir. Oturum doğrulamasında hesap kaynağı ve rol tekrar kontrol edilir; oturum uygulama yeniden başlatılınca geçersiz kılınır.

## Temel Kullanıcı Akışları

### Ürün Arama

1. Kullanıcı arama kutusuna metin girer.
2. JavaScript isteği 250 ms bekledikten sonra `/Home/Ara` adresine gönderir.
3. Controller kategori ve arama metniyle `StoreService.GetProducts` çağırır.
4. Ürünler `ProductOrdering` ile sıralanır.
5. `_ProductResults` kısmi görünümü tarayıcıda değiştirilir.

### Sepete Ekleme

1. Kullanıcı ürün kartındaki ekleme düğmesini kullanır.
2. POST isteği `[ValidateAntiForgeryToken]` ile doğrulanır.
3. Ürün bulunur ve mevcut oturum sepeti okunur.
4. Miktar bir artırılır.
5. `SyncCartReservation` stokta yeterli alan olup olmadığını kontrol eder.
6. Stoğun ayrılan kısmı iki saatlik rezervasyon olarak saklanır.
7. Oturuma güncellenmiş sepet JSON'u yazılır.

### Sipariş Verme

1. Kullanıcı `[Authorize]` korumalı ödeme sayfasına açılır.
2. Adres ve ödeme yöntemi zorunlu alan doğrulamalarından geçirilir.
3. Kart seçilmişse kart bilgileri ek doğrulamadan geçirilir.
4. Oturumda rezerve edilen sepet ile gönderilen sepet miktarları karşılaştırılır.
5. Sipariş satırları ve toplam hesaplanır.
6. Sipariş numarası oluşturulur ve `store.json` içine kaydedilir.
7. Oturum rezervasyonu kaldırılır ve oturum sepeti boşaltılır.
8. Kullanıcı sipariş tamamlandı ekranına yönlendirilir.

### Ürün Yönetimi

1. Yalnızca `Admin` rolü yönetim paneline erişebilir.
2. Yeni ürün formu kategoriyi, fiyatı, stok adedi, performans puanını ve görseli doğrular.
3. Görsel varsa uzantı ve imza kontrolünden sonra `wwwroot/uploads/products` altına yazılır.
4. Ürün `StoreService` üzerinden `store.json` dosyasına kaydedilir.

## Veri Saklama

| Dosya | İçerik |
| --- | --- |
| `App_Data/store.json` | Ürünler, siparişler, rezervasyonlar, çöp kutusu, kalıcı silinen örnek ürün adları |
| `App_Data/accounts.json` | Müşteri hesapları ve parola hashleri |
| `App_Data/admin-accounts.json` | Veritabanı benzeri ek yönetici hesapları ve parola hashleri |
| `App_Data/admin-audit.json` | Son 500 yönetici işlem kaydı |
| `App_Data/product-image-sources.json` | Ürün görsel kaynak meta verisi |

Bu proje geliştirme/demonstrasyon amaçlı dosya tabanlı veri depolama kullanır. Çok kullanıcılı üretim ortamı için tablo tabanlı bir veritabanı, EF Core veya benzeri bir veri katmanı ve aktarım/deadlock koruması önerilir.

Hesap ve yönetici parolaları düz metin olarak tutulmaz; ASP.NET Core `PasswordHasher` tarafından üretilen hash değerleri dosyalarda saklanır.

## Rotalar

| Controller | Başlıca Action'lar |
| --- | --- |
| `HomeController` | `/`, `/Home/Ara` |
| `HesapController` | Kayıt, giriş, çıkış, profil, profil bilgisi ve şifre güncelleme |
| `SepetController` | Sepet, sepete ekleme, güncelleme, ödeme, tamamlandı, siparişlerim |
| `DarbogazController` | İşlemci ve ekran kartı darboğaz testi |
| `AdminController` | Yönetim paneli, stok, ürün çöp kutusu, kullanıcı rolleri ve yönetici hesapları |

Standart route kalıbı:

```text
/{controller}/{action}/{id?}
```

Varsayılan controller `Home`, varsayılan action `Index` şeklindedir.

## Stok ve Rezervasyon Kuralları

- Ürün ilk eklenirken seed stok değerleri kullanılır.
- Sepete eklenen her ürün satın alınana kadar rezervasyon stoğuna alınır.
- Rezervasyon süresi **2 saat**tir.
- Kullanıcı miktarı değiştirir veya sepeti güncellerse mevcut rezervasyon kaldırılıp ürünler yeniden ayrılır.
- Aynı miktarda yapılan ve rezervasyon süresinin 30 dakikadan fazla kaldığı senkronlamalarda mevcut rezervasyon korunur.
- Rezervasyon süresi dolunca ayrılan stoklar tekrar ürün stoğuna iade edilir.
- Sipariş oluşturulurken oturum rezervasyonunun sepetle birebir eşleşmesi gerekir.
- Bir ürün yönetim panelinden çöp kutusuna alınırsa aktif rezervasyonları kaldırılır; ayrılmış stoklar ürüne iade edilir.
- Çöp kutusundaki ürünler **1 gün** sonra arka plan servisi tarafından kalıcı silme işlemine uygun hale getirilir.
- Temizlik servisi her **1 dakika**da bir çalışır.
- Kritik stok görünümü stok adedi **3'ten küçük** ürünleri listeler.

## Güvenlik Önlemleri

- Tüm state-değiştiren POST işlemlerinde antiforgery token kullanılır.
- Yönetim controller'ı rol tabanlı `[Authorize(Roles = "Admin")]` ile korunur.
- Ödeme ve sipariş ekranları `[Authorize]` ile korunur.
- Session ve authentication cookie'leri `HttpOnly` ve `SameSite=Lax` olarak ayarlanmıştır.
- Session cookie'si essential olarak işaretlenmiştir.
- Üretim ortamında HTTPS yönlendirmesi ve HSTS etkinleştirilir.
- Görsel yüklemede maksimum dosya boyutu 5 MB'dir.
- Görsel uzantısı, dosya imzası ve sadece JPG/PNG/WebP türleri kontrol edilir.
- Kart numarasının yalnızca son dört rakamı sipariş kaydında saklanır.
- Admin oturumu uygulama başlangıcından önce issue edilmiş cookie ise reddedilir.
- Oturumun yaşlanmasını önlemek için sliding cookie expiration kullanılabilir.

## Geliştirme ve Bakım

### Derleme

```powershell
dotnet build
```

### Çalıştırma

```powershell
dotnet run --launch-profile https
```

### Hata ayıklama

HTTP geliştirme sunucusu için:

```powershell
dotnet run --launch-profile http
```

Hata sayfası üretim ortamında `/Home/Error` üzerinden yönlendirilir.

### Yeni veri ekleme

- Ürün için `StoreService.AddProduct` veya yönetim paneli kullanılmalıdır.
- Yeni müşteri hesapları `/Hesap/Kayit` üzerinden oluşturulur.
- Yeni yönetici hesapları sadece yönetim panelindeki Yönetici formundan oluşturulur.
- JSON dosyaları elle düzenleniyorsa JSON geçerli kalmalı ve uygulama kapalıyken yapılmalıdır.

### Üretim öncesi öneriler

- Yönetici parolasını kaynak kontrolünden ve koddan kaldırın.
- Dosya tabanlı depoyu gerçek bir veritabanına taşıyın.
- Gerçek ödeme sağlayıcısı entegrasyonu ekleyin.
- Yükleme dosya adlarını ve dosya türlerini sunucu tarafında sıkılaştırın.
- Dağıtık oturum ve rezervasyon mekanizması ekleyin.
- Yapılandırma için secret manager veya ortam değişkenleri kullanın.
- Loglama ve merkezi izleme ekleyin.

## Algoritma Akışları

Tüm akış diyagramları için [ALGORITMA_AKISI.md](ALGORITMA_AKISI.md) dosyasına bakınız.
