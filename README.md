
# Intellium Team Tasks API

Intellium Backend Geliştirici Stajı vaka çalışması kapsamında geliştirilen görev yönetimi REST API projesidir.

Proje; C#, ASP.NET Core Web API, Entity Framework Core ve SQLite kullanılarak geliştirilmiştir.

## Özellikler

- Görev oluşturma, listeleme, detay görüntüleme, güncelleme ve silme
- Sayfalama ve duruma veya atanan kullanıcıya göre filtreleme
- Görev atama ve öncelik yönetimi
- Kontrollü görev durumu geçişleri: `ToDo` → `InProgress` → `Done`
- Kullanıcı başına en fazla 3 eş zamanlı `InProgress` görevi
- Alt görev oluşturma, listeleme ve tamamlama
- Görev durum geçmişinin saklanması ve işlemi yapan kullanıcı, önceki/yeni durum ve zaman bilgisiyle görüntülenmesi
- Görev durumu değiştirme işlemlerinde rol ve yetki kontrolü
- Tüm kullanıcıları kapsayan iş yükü raporu
- Otomatik iş kuralı ve raporlama testleri
- 10.000 görev üzerinden performans testi yapabilen veri üretici

## Kullanılan Teknolojiler

- .NET 10
- ASP.NET Core Web API
- Entity Framework Core 10
- SQLite
- xUnit
- Swagger / OpenAPI

## Gereksinimler

- .NET 10 SDK

## Kurulum ve Çalıştırma

Depoyu bilgisayarınıza klonlayın:

```bash
git clone https://github.com/berre6/IntelliumTaskApi.git
cd IntelliumTaskApi
```

Bağımlılıkları yükleyin:

```bash
dotnet restore
```

API'yi çalıştırın:

```bash
dotnet run
```

Uygulama başlatıldığında SQLite veritabanı (`intellium.db`) oluşturulur ve başlangıç kullanıcıları otomatik olarak eklenir.

Varsayılan veritabanı bağlantı ayarı `appsettings.json` dosyasında tanımlanmıştır.

## Başlangıç Kullanıcıları

Uygulama aşağıdaki kullanıcıları otomatik olarak oluşturur:

| ID | Kullanıcı | Rol |
|---|---|---|
| 1 | Ayşe | Admin |
| 2 | Mehmet | Member |
| 3 | Zeynep | Member |
| 4 | Can | Member |

## İstek Yapan Kullanıcının Belirlenmesi

Her API isteğinde `X-User-Id` HTTP başlığının gönderilmesi gerekir.

Örnek:

```http
X-User-Id: 1
```

- `1`: Yönetici (Admin)
- `2`, `3`, `4`: Üye (Member)

Bu başlık, vaka çalışmasının kapsamına uygun olarak isteği yapan kullanıcıyı belirlemek için kullanılır. Gerçek bir kimlik doğrulama mekanizması değildir.

Eksik, geçersiz veya veritabanında bulunmayan kullanıcı kimlikleri reddedilir.

## API Endpoint'leri

### Görevler

| HTTP Metodu | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/tasks` | Görevleri sayfalayarak ve filtreleyerek listeler |
| GET | `/api/tasks/{taskId}` | Görev detayını getirir |
| POST | `/api/tasks` | Yeni görev oluşturur |
| PUT | `/api/tasks/{taskId}` | Görevi günceller |
| DELETE | `/api/tasks/{taskId}` | Görevi siler |
| PATCH | `/api/tasks/{taskId}/status` | Görev durumunu ilerletir |
| GET | `/api/tasks/{taskId}/history` | Görevin durum değişiklik geçmişini getirir |

Görev listesinde `status`, `assignedUserId`, `page` ve `pageSize` parametreleriyle filtreleme ve sayfalama yapılabilir.

Durum geçmişi yanıtında değişikliği yapan kullanıcının ID ve kullanıcı adı, önceki durum, yeni durum ve değişiklik zamanı bulunur.

### Alt Görevler

| HTTP Metodu | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/tasks/{taskId}/subtasks` | Alt görevleri listeler |
| POST | `/api/tasks/{taskId}/subtasks` | Alt görev oluşturur |
| PATCH | `/api/tasks/{taskId}/subtasks/{subtaskId}/complete` | Alt görevi tamamlar |

Tamamlanmamış alt görevi bulunan bir ana görev `Done` durumuna geçirilemez.

### Raporlama

| HTTP Metodu | Endpoint | Açıklama |
|---|---|---|
| GET | `/api/reports/workload` | Tüm kullanıcıların iş yükü raporunu getirir |

İş yükü raporunda her kullanıcı için şu bilgiler sunulur:

- Açık görev sayısı (`ToDo` + `InProgress`)
- Gecikmiş görev sayısı
- Son 30 günde tamamlanan görevlerin ortalama tamamlanma süresi

Hiç görevi olmayan kullanıcılar da raporda yer alır.

## Swagger / OpenAPI

Uygulama Development ortamında çalıştırıldığında Swagger arayüzüne şu adresten erişilebilir:

```text
/swagger
```

Swagger üzerinden `X-User-Id` başlığı tanımlanarak farklı kullanıcılar adına API istekleri gönderilebilir.

## Testlerin Çalıştırılması

Otomatik testleri çalıştırmak için:

```bash
dotnet test ./IntelliumTaskApi.Tests/IntelliumTaskApi.Tests.csproj
```

Mevcut test paketi toplam 25 test içerir. Görev iş kuralları, iş yükü raporu hesaplamaları, durum geçmişi sorgulaması, global hata yönetimi ve başlık doğrulaması test edilmektedir.

## Performans Testi

Performans testi için ayrı bir konsol projesi kullanılarak örnek veriler oluşturulur. Bu işlem API'nin geliştirme veritabanından bağımsız bir SQLite veritabanı üzerinde gerçekleştirilir.

Veri üreticisini çalıştırmak için:

```bash
dotnet run --project ./IntelliumTaskApi.DataGenerator/IntelliumTaskApi.DataGenerator.csproj
```

Oluşturulan örnek veri:

- 4 kullanıcı
- 10.000 görev
- 9.000 görev durum geçmişi kaydı

Veri üretiminin ardından gerçek iş yükü raporu servis metodu çalıştırılır ve sorgu süresi ölçülür.

### Performans Testi Sonuçları

Yerel SQLite test ortamında alınan ölçüm sonuçları:

| Ölçüm | Sonuç |
|---|---:|
| Görev sayısı | 10.000 |
| Durum geçmişi kaydı | 9.000 |
| 5 ölçümün ortalama sorgu süresi | 17,53 ms |
| Medyan sorgu süresi | 16,88 ms |

İlk sorgu ısınma amacıyla çalıştırılmış ve beş ölçüme dahil edilmemiştir. Sonuçlar donanım ve çalışma ortamına göre değişebilir.

Teknik kararlar, sorgu yaklaşımı, indeksler ve eşzamanlılık değerlendirmesi için [KARARLAR.md](KARARLAR.md) dosyasına bakabilirsiniz.

## Proje Yapısı

```text
IntelliumTaskApi/
├── Controllers/
├── Data/
├── DTOs/
├── Middleware/
├── Models/
├── Services/
├── IntelliumTaskApi.Tests/
├── IntelliumTaskApi.DataGenerator/
├── IntelliumTaskApi.csproj
├── Program.cs
├── appsettings.json
└── KARARLAR.md
```

## Tasarım Kararları

İş kuralları servis katmanında uygulanarak HTTP isteklerinin yönetildiği Controller katmanından ayrılmıştır.

SQLite, yerel geliştirme ve test kolaylığı nedeniyle tercih edilmiştir. Eş zamanlı görev başlatma isteklerinde oluşabilecek sınır ihlali riski ve alınan teknik kararlar `KARARLAR.md` dosyasında açıklanmıştır.

## Lisans

Bu proje, Intellium Backend Geliştirici Stajı vaka çalışması kapsamında geliştirilmiştir.
