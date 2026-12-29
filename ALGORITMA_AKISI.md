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
    A["Giriş sayfası"] --> B{"Giriş türü"}
    B -->|"Müşteri"| C["Müşteri hesabını doğrula"]
    B -->|"Yönetici"| D["Yönetici girişini doğrula"]
    C --> E{"Ad soyad ve parola eşleşti mi"}
    E -->|"Hayır"| F["Hata mesajı göster"]
    E -->|"Evet"| G["Müşteri ClaimPrincipal oluştur"]
    D --> H{"Ek yönetici hesabı var mı"}
    H -->|"Evet"| I["PasswordHasher ile parolayı doğrula"]
    H -->|"Hayır"| J["Admin ortam ayarlarını doğrula"]
    I --> K{"Ek yönetici geçerli mi"}
    J --> L{"Yapılandırılan bilgiler eşleşti mi"}
    K -->|"Hayır"| F
    K -->|"Evet"| M["Yönetici ClaimPrincipal oluştur"]
    L -->|"Hayır"| F
    L -->|"Evet"| M
    G --> N["Cookie oturumunu oluştur"]
    M --> N
    N --> O{"Kullanıcı rolü"}
    O -->|"Admin"| P["/Admin/Index"]
    O -->|"Customer"| Q["Yerel ReturnUrl veya /Home/Index"]
    R["Sonraki yetkili istek"] --> S{"Cookie geçerli mi"}
    S -->|"Hayır"| T["/Hesap/Giris"]
    S -->|"Evet"| U{"Rol ve hesap hâlâ aktif mi"}
    U -->|"Hayır"| T
    U -->|"Evet"| V["İsteğe izin ver"]
```

## 3. Ürün Arama ve Sıralama Akışı

```mermaid
flowchart TD
    A["Kullanıcı arama metni girer"] --> B["250 ms arama gecikmesi"]
    B --> C["GET /Home/Ara isteği"]
    C --> D["StoreService.GetProducts çağrılır"]
    D --> E{"Kategori seçili mi"}
    E -->|"Evet"| F["Kategoriye göre filtrele"]
    E -->|"Hayır"| G["Kategori filtresi uygulama"]
    F --> H{"Arama metni dolu mi"}
    G --> H
    H -->|"Evet"| I["Ürün adında veya açıklamada ara"]
    H -->|"Hayır"| J["Filtrelenmiş ürün listesini al"]
    I --> J
    J --> K["Süresi dolmuş rezervasyonları sonlandır"]
    K --> L["ProductOrdering ile sırala"]
    L --> M["Hazır sistemler önce"]
    M --> N["Kategori adına göre sırala"]
    N --> O["Ürün adına göre sırala"]
    O --> P["_ProductResults partial view"]
    P --> Q["Ürün alanını canlı olarak güncelle"]
    Q --> R["Tarayıcı URL ve arama durumunu güncelle"]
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
    A["Güncelle POST isteği"] --> B{"Adetlerden herhangi biri negatif mi"}
    B -->|"Evet"| C["Hatayı göster ve /Sepet/Index"]
    B -->|"Hayır"| D["Oturum sepetini al"]
    D --> E["Gönderilen her ürün adedini kontrol et"]
    E --> F{"Adet 0 veya ürün bulunamadı mı"}
    F -->|"Evet"| G["Ürünü sepetten çıkar"]
    F -->|"Hayır"| H["Ürünü yeni adede ayarla"]
    G --> I["SyncCartReservation çağır"]
    H --> I
    I --> J{"Stok nedeniyle rezerve adet değişti mi"}
    J -->|"Evet"| K["Sepeti mevcut rezerve adete ayarla"]
    K --> L["Stok değişti uyarısını göster"]
    J -->|"Hayır"| M["Sepeti kaydet"]
    L --> M
    M --> N{"Ödemeye devam istendi mi"}
    N -->|"Evet ve stok değişmedi"| O["/Sepet/Odeme"]
    N -->|"Hayır veya stok değişti"| P["/Sepet/Index"]
```

## 6. Ödeme ve Sipariş Oluşturma

```mermaid
flowchart TD
    A["Ödeme sayfası"] --> B{"Kullanıcı oturum açmış mı"}
    B -->|"Hayır"| C["/Hesap/Giris"]
    B -->|"Evet"| D["Sepetteki ürünleri yükle"]
    D --> E{"Sepet dolu mı"}
    E -->|"Hayır"| F["/Sepet/Index"]
    E -->|"Evet"| G["Adres ve ödeme bilgilerini al"]
    G --> H["ModelState doğrula"]
    H -->|"Geçersiz"| I["Hataları ödeme görünümünde göster"]
    H -->|"Geçerli"| J{"Ödeme yöntemi"}
    J -->|"Kart"| K["Kart bilgilerini doğrula"]
    J -->|"Kapıda ödeme"| L["Ödeme durumunu ayarla"]
    K --> M{"Kart geçerli mi"}
    M -->|"Hayır"| I
    M -->|"Evet"| N["Kartın son 4 hanesini al"]
    L --> O["Kapıda ödeme bilgisi hazır"]
    N --> O
    O --> P["Oturum rezervasyonunu POST sepetiyle karşılaştır"]
    P --> Q{"Rezervasyon ve sepet birebir eşleşiyor mu"}
    Q -->|"Hayır"| R["Stok değişti uyarısı"]
    Q -->|"Evet"| S["Sipariş satırlarını ve toplamı oluştur"]
    S --> T["8 karakterlik sipariş numarası oluştur"]
    T --> U["store.json dosyasına siparişi ekle"]
    U --> V["Aktif oturum rezervasyonunu kaldır"]
    V --> W["Sepet oturumunu boşalt"]
    W --> X["/Sepet/Tamamlandi"]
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
