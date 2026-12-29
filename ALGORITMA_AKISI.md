# LEVYPC Algoritma Akış Diyagramları

Bu dosya, projenin başlıca iş akışlarını ve karar noktalarını Mermaid diyagramlarıyla gösterir.

## 1. Genel MVC İstek Akışı

```mermaid
flowchart TD
    A[Tarayıcı] --> B{İstek türü}
    B -->|Sayfa GET| C[Controller Action]
    B -->|Form POST| D[Model Binding]
    D --> E[DataAnnotations Kontrolü]
    E -->|Geçersiz| F[Hata mesajlı görünüm]
    E -->|Geçerli| G[ValidateAntiForgeryToken]
    G -->|Başarılı| C
    G -->|Başarısız| H[403 / İstek reddi]
    C --> I[Service katmanı]
    I --> J{Ürün / Hesap / Sipariş verisi}
    J -->|Okuma| K[App_Data JSON veya bellek]
    J -->|Yazma| L[Geçici .tmp dosyası]
    L --> M[Atomik dosya taşıma]
    K --> N[Razor View Model]
    M --> N
    N --> O[Razor görünümünün HTML çıktısı]
    O --> A
```

## 2. Kimlik Doğrulama ve Yetki Akışı

```mermaid
flowchart TD
    A[Giriş sayfası] --> B{Giriş türü}
    B -->|Müşteri| C[Müşteri hesabında doğrula]
    B -->|Yönetici| D[Admin hesabında doğrula]
    D --> E{Eklenen admin hesabı var mı}
    E -->|Evet| F[PasswordHasher doğrula]
    E -->|Hayır| G[Environment yapılandırmasını doğrula]
    C --> H{Ad soyad + parola eşleşti mi}
    H -->|Hayır| I[Hata göster]
    H -->|Evet| J[ClaimPrincipal oluştur]
    F --> K{Parola doğru mu}
    G --> K
    K -->|Hayır| I
    K -->|Evet| J
    J --> L[Cookie oturumu oluştur]
    L --> M{Kullanıcı rolü}
    M -->|Admin| N[/Admin/Index]
    M -->|Customer| O[ReturnUrl veya ana sayfa]
    P[Sonraki istek] --> Q{Cookie geçerli mi}
    Q -->|Hayır| R[/Hesap/Giris]
    Q -->|Evet| S{Rol/hesap hala aktif mi}
    S -->|Hayır| R
    S -->|Evet| T[İstek devam eder]
```

## 3. Ürün Arama ve Sıralama Akışı

```mermaid
flowchart TD
    A[Kullanıcı arama metni girer] --> B[250 ms bekle]
    B --> C[/Home/Ara GET isteği]
    C --> D[StoreService.GetProducts]
    D --> E{Kategori filtresi var mı}
    E -->|Evet| F[Kategoriye göre filtrele]
    E -->|Hayır| G[Filtreleme yapma]
    F --> H{Arama metni var mı}
    G --> H
    H -->|Evet| I[Ad veya açıklamada ara]
    H -->|Hayır| J[Ürün listesini al]
    I --> J
    J --> K[Rezervasyonları süresi dolmuşsa sonlandır]
    K --> L[Ürünleri sırala]
    L --> M[Hazır sistemler önce]
    M --> N[Kategoriye göre sırala]
    N --> O[Ürün adına göre sırala]
    O --> P[_ProductResults partial view]
    P --> Q[Sayfada ürün alanını güncelle]
```

## 4. Sepete Ürün Ekleme ve Stok Rezervasyonu

```mermaid
flowchart TD
    A[Ekle POST isteği] --> B[Antiforgery doğrula]
    B --> C{Ürün mevcut mı}
    C -->|Hayır| D[Stokta yok mesajı]
    C -->|Evet| E[Oturum sepetini oku]
    E --> F[İstenen adet = mevcut adet + 1]
    F --> G[SyncCartReservation çağır]
    G --> H[Süresi dolmuş rezervasyonları temizle]
    H --> I{Mevcut rezervasyon ile aynı sepet ve 30 dk'dan fazla süresi var mı}
    I -->|Evet| J[Aynı rezerve sepeti döndür]
    I -->|Hayır| K[Eski rezervasyonu kaldır ve stoğa iade et]
    K --> L[Sepetteki her ürün için]
    L --> M[Ayrılabilecek adet = minimum istenen adet, stok]
    M --> N{Adet > 0 mı}
    N -->|Evet| O[Ürün stokundan düş]
    N -->|Hayır| P[Ürünü rezervasyona ekleme]
    O --> Q[Yeni 2 saatlik rezervasyon oluştur]
    P --> R{Rezervasyon boş değil mi}
    Q --> R
    R -->|Evet| S[store.json güncelle]
    R -->|Hayır| T[Oturum sepetini kaydet]
    S --> T
    T --> U{İstenen adete ulaşıldı mı}
    U -->|Evet| V[Sepete ekleme başarılı]
    U -->|Hayır| W[Stok yetersiz mesajı]
```

## 5. Sepet Güncelleme

```mermaid
flowchart TD
    A[Güncelle POST isteği] --> B{Adetlerden negatif var mı}
    B -->|Evet| C[Hatayı göster ve sepete dön]
    B -->|Hayır| D[Oturum sepetini al]
    D --> E[Gönderilen her adet için]
    E --> F{Adet 0 veya ürün bulunamadı mı}
    F -->|Evet| G[Ürünü sepetten çıkar]
    F -->|Hayır| H[Ürünü yeni adede ayarla]
    G --> I[SyncCartReservation çağır]
    H --> I
    I --> J{Rezervasyon adedi değişti mi}
    J -->|Evet| K[Sepeti mevcut stoğa göre güncelle ve uyar]
    J -->|Hayır| L[Sepeti kaydet]
    K --> L
    L --> M{Ödemeye devam istendi mi}
    M -->|Evet ve rezerve sepet dolu| N[/Sepet/Odeme]
    M -->|Hayır veya değişiklik oldu| O[/Sepet/Index]
```

## 6. Ödeme ve Sipariş Oluşturma

```mermaid
flowchart TD
    A[Ödeme sayfası] --> B{Kullanıcı oturum açmış mı}
    B -->|Hayır| C[/Hesap/Giris]
    B -->|Evet| D[Sepetteki ürünleri yükle]
    D --> E{Sepet dolu mı}
    E -->|Hayır| F[Sepet sayfasına yönlendir]
    E -->|Evet| G[Adres ve ödeme bilgilerini al]
    G --> H[ModelState doğrula]
    H -->|Geçersiz| I[Hataları ekranda göster]
    H -->|Geçerli| J{Ödeme yöntemi}
    J -->|Kart| K[Kart detaylarını doğrula]
    J -->|Kapıda ödeme| L[Ödeme durumunu ayarla]
    K --> M{Kart geçerli mi}
    M -->|Hayır| I
    M -->|Evet| N[Son 4 haneyi al]
    L --> O[Ödeme bilgisi hazır]
    N --> O
    O --> P[Oturumdaki rezervasyon ile POST sepetini karşılaştır]
    P --> Q{Rezervasyon eşleşiyor ve ürünler var mı}
    Q -->|Hayır| R[Stok değişti uyarısı]
    Q -->|Evet| S[8 karakterlik benzersiz sipariş numarası]
    S --> T[Sipariş satırlarını ve toplamı oluştur]
    T --> U[store.json'a sipariş ekle]
    U --> V[Oturum rezervasyonunu kaldır]
    V --> W[Sepet oturumunu boşalt]
    W --> X[Sipariş tamamlandı sayfası]
    R --> I
```

## 7. Rezervasyon Süresi ve Stok İadesi

```mermaid
flowchart TD
    A[Rezervasyon oluşturuldu] --> B[ExpiresAt = UTCNow + 2 saat]
    B --> C{Herhangi bir stok işlemi çağrılır mı}
    C -->|Evet| D[ExpireReservations]
    D --> E[Süresi geçmiş rezervasyonları bul]
    E --> F{Süresi geçmiş rezervasyon var mı}
    F -->|Evet| G[Her satır için stok adedini iade et]
    G --> H[Rezervasyonu bellekte ve JSON'da kaldır]
    F -->|Hayır| I[Devam et]
    C -->|Arka plan| J[Ürün çöp kutusu temizleme periyodu]
    J --> K[StoreMaintenanceService 1 dakikada bir]
    K --> L[PurgeExpiredTrash]
```

## 8. Ürün Çöp Kutusu ve Kalıcı Silme

```mermaid
flowchart TD
    A[Ürün kaldır] --> B[Ürünü katalogdan çıkar]
    B --> C[Ürünün aktif rezervasyonlarını bul]
    C --> D[Rezervasyon adetlerini stoğa iade et]
    D --> E[Boş rezervasyonları kaldır]
    E --> F[Ürünü çöp kutusuna 1 gün ile ekle]
    F --> G[store.json kaydet]
    G --> H{Yönetici işlemi}
    H -->|Geri yükle| I[Ürünü kataloga ekle]
    H -->|Kalıcı sil| J[Yüklenen görsel varsa dosyayı sil]
    H -->|1 gün geçti| K[Arka plan temizlik]
    J --> L[Çöp kaydını kaldır]
    K --> L
    L --> M[Örnek ürünse yeniden seed edilmesini engelle]
    I --> N[store.json kaydet]
    M --> N
```

## 9. Darboğaz Hesaplama Algoritması

```mermaid
flowchart TD
    A[İşlemci ve ekran kartı seç] --> B[ID'leri StoreService'ten al]
    B --> C{Seçilen kategori doğru mu}
    C -->|Hayır| D[Geçerli seçim hatası]
    C -->|Evet| E[CPU puanı = PerformanceScore]
    E --> F[GPU puanı = PerformanceScore]
    F --> G[Fark = mutlak CPU - GPU]
    G --> H[MaxPuan = maksimum CPU, GPU]
    H --> I[Darbe yüzdesi = fark x 100 / MaxPuan]
    I --> J{CPU puanı GPU puanından küçük mü}
    J -->|Evet| K[CPU sınırlayıcı bileşen]
    J -->|Hayır| L[GPU sınırlayıcı bileşen]
    K --> M[Sonucu görünümde göster]
    L --> M
```

## 10. Yönetim Paneli İşlemleri

```mermaid
flowchart TD
    A[AdminController isteği] --> B{Admin rolü var mı}
    B -->|Hayır| C[Giriş veya erişim reddi]
    B -->|Evet| D{İşlem türü}
    D -->|Ürün ekle| E[Görsel ve alan doğrulama]
    D -->|Stok ekle| F[Adet > 0 ve ürün mevcut mı]
    D -->|Ürün kaldır| G[Çöp kutusuna taşı]
    D -->|Ürün geri yükle| H[Çöp kaydından kataloga taşı]
    D -->|Kalıcı sil| I[Görseli ve çöp kaydını sil]
    D -->|Yönetici ekle| J[Admin hesabını oluştur]
    D -->|Müşteri rolü değiştir| K[Customer veya Admin role ata]
    E --> L[StoreService veya dosya kaydı]
    F --> L
    G --> L
    H --> L
    I --> L
    J --> L
    K --> L
    L --> M[AdminAuditService'e işlem kaydı]
    M --> N[Başarı veya hata bildirimi]
    N --> O[Yönetim paneline yönlendir]
