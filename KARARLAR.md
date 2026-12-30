
# Teknik Kararlar ve Tasarım Notları

> Bu belge, Intellium Team Tasks API vaka çalışmasının geliştirme sürecinde alınan teknik kararları, tasarım gerekçelerini ve performans değerlendirmesini açıklar.

## 1. Teknoloji ve mimari tercihi

- **Tercih:** C# ve .NET 10 Web API, Controller tabanlı mimari.
- **Neden:** Vaka çalışmasının zorunlu teknoloji gereksinimini karşılar. Controller yapısı HTTP isteklerini ve yanıtlarını düzenli biçimde yönetmemizi sağlar.
- **Alternatif:** Minimal API.
- **Takas:** Controller mimarisi başlangıçta biraz daha fazla dosya ve yapı gerektirir; ancak endpoint sayısı ve iş kuralları arttıkça kodun düzenlenmesini kolaylaştırır.

## 2. Veritabanı ve veri erişimi

- **Tercih:** İlişkisel SQLite veritabanı ve Entity Framework Core.
- **Neden:** Kullanıcılar, görevler, alt görevler ve durum geçmişi arasında ilişkiler kurulmasını sağlar. SQLite yerel geliştirme ve kolay kurulum için uygundur.
- **Alternatif:** SQL Server veya PostgreSQL.
- **Takas:** SQLite hafif ve kurulumu kolaydır. Ancak eşzamanlı yazma işlemlerinde daha sınırlıdır; üretim ortamındaki yüksek eşzamanlılık ihtiyaçları için farklı bir veritabanı tercih edilebilir.

## 3. İş kurallarının konumu

- **Tercih:** İş kuralları Controller sınıflarından ayrılarak servis katmanında uygulanmıştır.
- **Neden:** Görev durumunun ilerletilmesi, aktif görev sınırı ve alt görev kontrolü gibi kuralların tek bir yerde yönetilmesini ve test edilmesini kolaylaştırır.
- **Alternatif:** Kuralları doğrudan Controller metotlarında uygulamak.
- **Takas:** Servis katmanı ek dosyalar ve başlangıçta biraz daha fazla yapı gerektirir; buna karşılık tekrarları azaltır ve bakım kolaylığı sağlar.

## 4. İstek yapan kullanıcının belirlenmesi

- **Tercih:** Her istekte `X-User-Id` HTTP başlığı kullanılmaktadır.
- **Neden:** Vaka çalışmasında kimlik doğrulama sistemi zorunlu değildir. Bu yöntem, isteği yapan kullanıcının belirlenmesini basit ve test edilebilir biçimde sağlar.
- **Alternatif:** JWT tabanlı kimlik doğrulama.
- **Takas:** Header yöntemi gerçek bir kimlik doğrulama veya güvenlik mekanizması değildir. Bu nedenle yalnızca vaka çalışmasının kapsamına uygun bir kullanıcı belirleme yöntemidir.

## 5. Eşzamanlı görev başlatma problemi

### Problem

Mehmet'in iki adet `InProgress` görevi olduğunu varsayalım. Mehmet ve yönetici Ayşe aynı anda Mehmet için farklı görevleri başlatırsa, her iki istek de aktif görev sayısını kontrol edebilir.

Eğer iki istek de diğerinin değişikliğini henüz görmeden işlem yaparsa, ikisi de başarılı olabilir ve Mehmet'in aktif görev sayısı dördü bulabilir.

### Mevcut yaklaşım ve risk

Uygulama, görev başlatılmadan önce ilgili kullanıcının `InProgress` görevlerini sayar ve sayı üç veya daha fazlaysa işlemi reddeder.

Ancak bu kontrol ve görev güncellemesi arasında açık bir transaction veya eşzamanlılık kontrolü bulunmamaktadır. Dolayısıyla eşzamanlı iki istek aynı anda kontrol yaptığında ikisi de sınırın aşılmadığını görebilir.

Bu nedenle mevcut uygulama normal isteklerde üç görev sınırını uygular; fakat eşzamanlı istekler altında bu sınırı kesin olarak garanti etmez.

### Önleme yaklaşımı

Kontrol ve güncelleme işlemi veritabanı seviyesinde uygun bir transaction ve eşzamanlılık stratejisiyle korunmalıdır.

SQLite'ın yazma kilidi davranışı dikkate alınmalıdır. Daha yüksek eşzamanlılık gerektiren veritabanlarında uygun kilitleme veya serileştirme stratejileri değerlendirilebilir.

## 6. İş yükü raporu sorgusu ve indeksler

### Raporun hesaplanması

`GET /api/reports/workload` endpoint'i her kullanıcı için şu bilgileri üretir:

- Açık görev sayısı: `ToDo` ve `InProgress` görevlerin toplamı.
- Gecikmiş görev sayısı: Son tarihi geçmiş ve `Done` olmayan görevler.
- Ortalama tamamlanma süresi: Son 30 günde tamamlanan görevlerin `InProgress` durumuna geçişi ile `Done` durumuna geçişi arasındaki ortalama süre.

Rapor sorgusunda:

1. Kullanıcılar ayrı olarak alınır. Böylece hiç görevi olmayan kullanıcılar da raporda yer alır.
2. Açık görevler kullanıcı bazında gruplanarak sayılır.
3. Gecikmiş görevler kullanıcı bazında gruplanarak sayılır.
4. Son 30 günde tamamlanan görevlerin durum geçmişleri görevlerle birleştirilir. Her görev için tamamlanma zamanından önceki en son `InProgress` kaydı bulunur.
5. Tamamlanma sürelerinin ortalaması kullanıcı bazında hesaplanır.

Görev sayımları ve durum geçmişi sorguları veritabanında gerçekleştirilir. Ortalama sürelerin son gruplandırma ve hesaplama işlemi uygulama tarafında yapılır.

### Kullanılan indeksler

`AppDbContext` içerisinde şu indeksler tanımlanmıştır:

- `Tasks(AssignedUserId, Status)`: Kullanıcıya ve görev durumuna göre filtreleme ve gruplama işlemlerini destekler.
- `Tasks(Status, DueDate)`: Durum ve son tarih üzerinden yapılan sorguları destekler.
- `TaskStatusHistories(TaskItemId, ToStatus, ChangedAt)`: Göreve ait belirli durum geçmişlerini ve zaman sıralamasını bulmayı destekler.

İndeksler sorgularda kullanılan filtreleme ve ilişkilendirme alanlarına göre seçilmiştir.

### Performans testi

Performans testi için ayrı bir SQLite veritabanı ve veri üretici konsol projesi kullanılmıştır. Böylece API'nin geliştirme veritabanı değiştirilmeden test yapılabilmiştir.

Üretilen veri:

- Kullanıcı sayısı: 4
- Görev sayısı: 10.000
  - 4.000 `ToDo`
  - 3.000 `InProgress`
  - 3.000 `Done`
- Durum geçmişi sayısı: 9.000

Ölçüm yöntemi:

- İlk sorgu ısınma amacıyla çalıştırılmış ve ölçümlere dahil edilmemiştir.
- Ardından aynı rapor sorgusu beş kez çalıştırılmıştır.
- Süreler `Stopwatch` ile milisaniye cinsinden ölçülmüştür.
- Ölçüm, yalnızca `GetWorkloadReportAsync()` metodunun çalışma süresini kapsar; veri üretimi ve uygulama başlangıcı dahil değildir.

| Ölçüm | Süre |
|---|---:|
| 1 | 16,88 ms |
| 2 | 16,58 ms |
| 3 | 18,74 ms |
| 4 | 16,30 ms |
| 5 | 19,17 ms |
| **Ortalama** | **17,53 ms** |
| **Medyan** | **16,88 ms** |

İlk ısınma öncesi ölçüm 113,46 ms olarak kaydedilmiştir; tekrarlı ölçümlerin ortalamasına dahil edilmemiştir.

Sonuçlar, kullanılan yerel SQLite test ortamında 10.000 görevli veri kümesi için rapor sorgusunun hızlı çalıştığını göstermektedir. Bu değerler belirli test ortamına aittir; farklı donanım ve eşzamanlı istek koşullarında değişebilir.

## 7. Global hata yönetimi (isteğe bağlı iyileştirme)

- **Tercih:** Beklenmeyen ve yakalanmamış hataları merkezi olarak ele almak için `GlobalExceptionMiddleware` eklenmiştir.
- **Neden:** Hata yakalama kodunun her Controller veya servis metodunda tekrar edilmesini önlemek, beklenmeyen hataları tutarlı biçimde yönetmek ve istemciye sunucuya ait hassas hata detaylarının gönderilmesini engellemek.
- **Çalışma şekli:**
  1. Middleware, kendisinden sonra çalışan bileşenlerden gelen beklenmeyen istisnaları yakalar.
  2. Hatanın ayrıntılarını sunucu tarafında `ILogger` aracılığıyla kaydeder.
  3. İstemciye HTTP 500 durum koduyla standart bir JSON yanıtı döndürür.
  4. Yanıta hata takibi için `traceId` ekler.
- **Örnek yanıt:**

```json
{
  "error": "An unexpected error occurred.",
  "traceId": "..."
}
```

- **Alternatif:** Her Controller metodunda ayrı `try-catch` blokları kullanmak.
- **Takas:** Merkezi middleware hata yönetimini sadeleştirir ve tutarlı hale getirir. Ancak yalnızca beklenmeyen hataları ele alır; beklenen iş kurallarına ait 400, 401, 403 ve 404 gibi HTTP yanıtlarının yerine geçmez.
- **Kapsam notu:** Global hata yönetimi, vaka çalışmasının zorunlu gereksinimleri arasında değildir. Projenin hata yönetimini ve bakım kolaylığını iyileştirmek amacıyla eklenmiş isteğe bağlı bir geliştirmedir.

