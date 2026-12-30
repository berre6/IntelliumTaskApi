# Teknik Kararlar ve Tasarım Notları

> Bu belge, Intellium Team Tasks API vaka çalışmasının geliştirme sürecinde alınan teknik kararları, tasarım gerekçelerini ve performans değerlendirmesini açıklar.

## 1. Teknoloji ve mimari tercihi

- **Karar:** C# ve .NET 10 Web API, Controller tabanlı mimari kullanılmıştır.
- **Neden:** Vaka çalışmasının zorunlu teknoloji gereksinimini karşılar. Controller yapısı HTTP isteklerini ve yanıtlarını düzenli biçimde yönetmemizi sağlar.
- **Alternatif:** Minimal API.
- **Bedeli:** Controller mimarisi başlangıçta biraz daha fazla dosya ve yapı gerektirir; ancak endpoint sayısı ve iş kuralları arttıkça kodun düzenlenmesini kolaylaştırır.

## 2. Veritabanı ve veri erişimi

- **Karar:** İlişkisel SQLite veritabanı ve Entity Framework Core kullanılmıştır.
- **Neden:** Kullanıcılar, görevler, alt görevler ve durum geçmişi arasında ilişkiler kurulmasını sağlar. SQLite yerel geliştirme ve kolay kurulum için uygundur.
- **Alternatif:** SQL Server veya PostgreSQL.
- **Bedeli:** SQLite hafif ve kurulumu kolaydır. Ancak eşzamanlı yazma işlemlerinde daha sınırlıdır; üretim ortamındaki yüksek eşzamanlılık ihtiyaçları için farklı bir veritabanı tercih edilebilir.

## 3. İş kurallarının konumu ve eşzamanlılık sınırı

- **Karar:** İş kuralları Controller sınıflarından ayrılarak servis katmanında uygulanmıştır. Görev durumunun ilerletilmesi, aktif görev sınırı, alt görev kontrolü ve durum değişikliği yetkisi servis katmanında yönetilir.
- **Neden:** Kuralların tek bir yerde bulunmasını, tekrarların azaltılmasını ve servislerin otomatik testlerle doğrudan sınanmasını sağlar.
- **Alternatif:** Kuralları doğrudan Controller metotlarında uygulamak.
- **Bedeli:** Servis katmanı ek dosyalar ve başlangıçta biraz daha fazla yapı gerektirir; buna karşılık bakım ve test kolaylığı sağlar.

### Eşzamanlı görev başlatma düşünme sorusu

**Mevcut kodda ne olur?**

Mehmet'in iki adet `InProgress` görevi olduğunu varsayalım. Mehmet ve yönetici Ayşe aynı anda Mehmet için farklı görevleri başlatırsa, her iki istek de aktif görev sayısını kontrol edebilir. İstekler birbirlerinin değişikliğini henüz görmeden kontrolü tamamlayıp güncelleme yaparsa ikisi de başarılı olabilir ve Mehmet'in aktif görev sayısı dördü bulabilir.

Uygulama, görev başlatılmadan önce ilgili kullanıcının `InProgress` görevlerini sayar ve sayı üç veya daha fazlaysa işlemi reddeder. Ancak bu kontrol ve görev güncellemesi arasında açık bir transaction veya eşzamanlılık kontrolü bulunmamaktadır. Bu nedenle mevcut uygulama normal isteklerde üç görev sınırını uygular; fakat eşzamanlı istekler altında bu sınırı kesin olarak garanti etmez.

**Sınır nasıl korunabilir?**

Kontrol ve güncelleme işlemi veritabanı seviyesinde uygun bir transaction ve eşzamanlılık stratejisiyle korunmalıdır. SQLite'ın yazma kilidi davranışı dikkate alınmalı; gerekirse işlemler uygun biçimde serileştirilmelidir. Daha yüksek eşzamanlılık gerektiren veritabanlarında uygun kilitleme veya atomik güncelleme stratejileri değerlendirilebilir.

## 4. İstek yapan kullanıcının belirlenmesi

- **Karar:** Her istekte `X-User-Id` HTTP başlığı kullanılmaktadır. Middleware bu değeri doğrular, kullanıcının veritabanında bulunup bulunmadığını kontrol eder ve geçerli kullanıcıyı istek bağlamına ekler.
- **Neden:** Vaka çalışmasında kayıt, giriş veya JWT tabanlı kimlik doğrulama zorunlu değildir. Bu yöntem, isteği yapan kullanıcının belirlenmesini basit ve test edilebilir biçimde sağlar.
- **Alternatif:** JWT tabanlı kimlik doğrulama.
- **Bedeli:** Header yöntemi gerçek bir kimlik doğrulama veya güvenlik mekanizması değildir. Bu nedenle yalnızca vaka çalışmasının kapsamına uygun bir kullanıcı belirleme yöntemidir.

## 5. İş yükü raporu sorgusu, indeksler ve performans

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

## Ek özellik: Global hata yönetimi

Global hata yönetimi, vaka çalışmasının zorunlu gereksinimleri arasında değildir. Hata yönetimini ve bakım kolaylığını iyileştirmek amacıyla `GlobalExceptionMiddleware` eklenmiştir.

- **Ne yapar?**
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
- **Bedeli:** Merkezi middleware hata yönetimini sadeleştirir ve tutarlı hale getirir. Ancak yalnızca beklenmeyen hataları ele alır; beklenen iş kurallarına ait 400, 401, 403 ve 404 gibi HTTP yanıtlarının yerine geçmez.
- **Projeye katkısı:** Tekrarlanan hata yakalama kodunu azaltır ve istemciye sunucuya ait hassas hata detaylarının gönderilmesini engeller.
