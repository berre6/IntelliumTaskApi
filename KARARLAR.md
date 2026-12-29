

# Teknik Kararlar ve Tasarım Notları

> Bu belge, Intellium Team Tasks API vaka çalışmasının geliştirme sürecinde alınan teknik kararları ve tasarım gerekçelerini açıklar. Uygulama ilerledikçe güncellenecektir.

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

- **Tercih:** İş kuralları Controller sınıflarından ayrılarak servis katmanında uygulanacaktır.
- **Neden:** Görev durumunun ilerletilmesi, aktif görev sınırı ve alt görev kontrolü gibi kuralların tek bir yerde yönetilmesini ve test edilmesini kolaylaştırır.
- **Alternatif:** Kuralları doğrudan Controller metotlarında uygulamak.
- **Takas:** Servis katmanı ek dosyalar ve başlangıçta biraz daha fazla yapı gerektirir; buna karşılık tekrarları azaltır ve bakım kolaylığı sağlar.

## 4. İstek yapan kullanıcının belirlenmesi

- **Tercih:** Her istekte `X-User-Id` HTTP başlığı kullanılacaktır.
- **Neden:** Vaka çalışmasında kimlik doğrulama sistemi zorunlu değildir. Bu yöntem, isteği yapan kullanıcının belirlenmesini basit ve test edilebilir biçimde sağlar.
- **Alternatif:** JWT tabanlı kimlik doğrulama.
- **Takas:** Header yöntemi gerçek bir kimlik doğrulama veya güvenlik mekanizması değildir. Bu nedenle yalnızca vaka çalışmasının kapsamına uygun bir kullanıcı belirleme yöntemidir.

## 5. Eşzamanlı görev başlatma problemi

### Problem

Mehmet'in iki adet `In Progress` görevi olduğunu varsayalım. Mehmet ve yönetici Ayşe aynı anda Mehmet için farklı görevleri başlatırsa, her iki istek de aktif görev sayısını kontrol edebilir.

Eğer iki istek de diğerinin değişikliğini henüz görmeden işlem yaparsa, ikisi de başarılı olabilir ve Mehmet'in aktif görev sayısı dördü bulabilir.

### Mevcut yaklaşım ve risk

Basit bir görev sayımı ve ardından güncelleme işlemi, eşzamanlı isteklerde bu problemi tek başına önleyemez. Her iki istek de sınırın aşılmadığını görerek devam edebilir.

### Önleme yaklaşımı

İşlem sırasında aktif görev sayısının kontrolü ve görev durumunun güncellenmesi atomik bir işlem olarak ele alınmalıdır. Veritabanı işlemleri, uygun kilitleme veya eşzamanlılık kontrolü ile desteklenmelidir.

SQLite gibi veritabanlarında yazma kilitlerinin davranışı dikkate alınmalıdır. Daha yüksek eşzamanlılık gerektiren ortamlarda veritabanına uygun satır kilitleme veya serileştirme stratejileri değerlendirilebilir.

**Not:** Nihai yaklaşım, uygulama ve testler tamamlandıktan sonra burada kullanılan gerçek yöntemle güncellenecektir.

## Performans ölçümü

İş yükü raporunun 10.000 görevle performansı test edilecek; kullanılan sorgu, indeksler ve ölçülen çalışma süresi uygulama tamamlandığında bu bölüme eklenecektir.

