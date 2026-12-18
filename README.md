# 🎓 MEY Akademi — Yeni Nesil Eğitim Kurumu Platformu

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API%20%26%20MVC-5C2D91?style=for-the-badge&logo=dotnet&logoColor=white)
![Architecture](https://img.shields.io/badge/Architecture-Clean%20Architecture-10B981?style=for-the-badge)
![Tests](https://img.shields.io/badge/Tests-xUnit-06B6D4?style=for-the-badge)

**MEY Akademi**, bir eğitim kurumunun hem kurumsal web portalını hem de akademik/operasyonel süreçlerini yönetmek amacıyla **C#** ve **.NET 10.0** kullanılarak **Clean Architecture (Temiz Mimari)** prensipleriyle geliştirilen modern bir web uygulamasıdır.

---

## ✨ Öne Çıkan Özellikler

* **Clean Architecture (Soğan / Katmanlı Mimari):** Bağımlılıkların dıştan içe (`Domain` çekirdeğine) doğru aktığı, sürdürülebilir, test edilebilir ve gevşek bağlı (loosely coupled) katman tasarımı.
* **Çift Sunum Katmanı (Dual Presentation):**
  * **RESTful Web API (`MeyAkademi.WebAPI`):** Mobil uygulamalar, SPA arayüzler ve dış entegrasyonlar için standart `Result<T>` sarmalayıcısına ve OpenAPI şemasına sahip servis uç noktaları.
  * **Modern Kurumsal Web Portalı (`MeyAkademi.WebUI`):** Glassmorphism, Bento Grid ve koyu tema (Indigo / Cyan / Emerald gradyanlı) tasarım diliyle hazırlanmış ASP.NET Core MVC kullanıcı arayüzü.
* **Hazır Soyutlama Altyapısı:** `BaseEntity`, `IGenericRepository<T>`, `IUnitOfWork`, `Result<T>` ve katman bazlı `DependencyInjection` genişletme metotları (`AddApplicationServices`, `AddInfrastructureServices`, `AddPersistenceServices`).

---

## 🏗️ Mimari Yapı ve Katmanlar

Proje, sorumlulukların net bir şekilde ayrıldığı 4 ana katman ve 1 test katmanından oluşmaktadır:

```mermaid
graph TD
    subgraph Presentation ["3. Presentation Katmanı (src/Presentation)"]
        WebAPI["MeyAkademi.WebAPI<br/>(RESTful API)"]
        WebUI["MeyAkademi.WebUI<br/>(ASP.NET Core MVC)"]
    end

    subgraph InfrastructureLayer ["2. Infrastructure Katmanı (src/Infrastructure)"]
        Persistence["MeyAkademi.Persistence<br/>(DbContext, Repositories, Migrations)"]
        Infrastructure["MeyAkademi.Infrastructure<br/>(Identity, Storage, External Services)"]
    end

    subgraph Core ["1. Core Katmanı (src/Core)"]
        Application["MeyAkademi.Application<br/>(Interfaces, DTOs, Features, Validators)"]
        Domain["MeyAkademi.Domain<br/>(Entities, Enums, ValueObjects, Events)"]
    end

    WebAPI --> Application
    WebAPI --> Infrastructure
    WebAPI --> Persistence
    WebUI --> Application

    Infrastructure --> Application
    Persistence --> Application
    Application --> Domain
```

### 📂 Klasör ve Proje Ağacı

```text
mey-akademi/
├── global.json
├── MeyAkademi.sln
├── src/
│   ├── Core/
│   │   ├── MeyAkademi.Domain/                # Çekirdek İş Varlıkları (Sıfır Dış Bağımlılık)
│   │   │   ├── Common/BaseEntity.cs
│   │   │   ├── Entities/
│   │   │   ├── Enums/
│   │   │   ├── Events/
│   │   │   ├── Exceptions/
│   │   │   └── ValueObjects/
│   │   └── MeyAkademi.Application/           # İş Kuralları, Soyutlamalar ve Use-Case'ler
│   │       ├── Common/Models/Result.cs
│   │       ├── DTOs/
│   │       ├── Exceptions/
│   │       ├── Features/
│   │       ├── Interfaces/
│   │       │   ├── Repositories/             # IGenericRepository, IUnitOfWork
│   │       │   └── Services/
│   │       ├── Mappings/
│   │       ├── Validators/
│   │       └── DependencyInjection.cs
│   ├── Infrastructure/
│   │   ├── MeyAkademi.Persistence/           # Veritabanı ve Veri Erişim Katmanı
│   │   │   ├── Configurations/
│   │   │   ├── Contexts/
│   │   │   ├── Migrations/
│   │   │   ├── Repositories/
│   │   │   ├── Seeds/
│   │   │   └── DependencyInjection.cs
│   │   └── MeyAkademi.Infrastructure/        # Dış Servisler ve Altyapı Bileşenleri
│   │       ├── Identity/
│   │       ├── Services/
│   │       ├── Storage/
│   │       └── DependencyInjection.cs
│   └── Presentation/
│       ├── MeyAkademi.WebAPI/                # RESTful API Sunum Katmanı
│       │   ├── Controllers/
│       │   │   ├── BaseApiController.cs
│       │   │   └── HealthController.cs
│       │   ├── Filters/
│       │   ├── Middlewares/
│       │   └── Program.cs
│       └── MeyAkademi.WebUI/                 # Modern Kurumsal MVC Web Portalı
│           ├── Controllers/HomeController.cs
│           ├── Views/
│           │   ├── Home/                     # Index, About, VisionMission, Contact
│           │   └── Shared/_Layout.cshtml
│           └── wwwroot/css/site.css
└── tests/
    └── MeyAkademi.UnitTests/                 # xUnit Birim Test Projesi
```

---

## 🖥️ Kurumsal Web Portalı (`MeyAkademi.WebUI`) Sayfaları

| Sayfa | Rota (URL) | Açıklama |
| :--- | :--- | :--- |
| **Ana Sayfa** | `/` | Hero alanı, kurumsal başarı metrikleri, Akıllı Kampüs Ekosistemi özeti ve Bento Grid eğitim modeli kartları. |
| **Hakkımızda** | `/hakkimizda` | Kurum hikayesi, eğitim yaklaşımı, gelişim zaman çizelgesi (timeline) ve akademik kadro/kampüs özellikleri. |
| **Vizyon & Misyon** | `/vizyon-misyon` | Kurumsal gelecek vizyonu, varlık misyonu ve 4 temel değer (Bilimsellik & Etik, İnovasyon, İnsan & Doğa Saygısı, Mükemmeliyet). |
| **İletişim** | `/iletisim` | Merkez kampüs iletişim bilgileri ve çalışan, geri bildirimli **Bilgi & Ön Kayıt Formu**. |

---

## 🚀 Kurulum ve Çalıştırma

### Gereksinimler
* [.NET 10.0 SDK](https://dotnet.microsoft.com/download) (`10.0.404` veya üzeri)

### 1. Projeyi Klonlayın ve Derleyin
```bash
git clone https://github.com/cihatkama/mey-akademi.git
cd mey-akademi
dotnet build MeyAkademi.sln
```

### 2. Veritabanını Hazırlayın
Proje EF Core + SQL Server kullanır. Varsayılan bağlantı cümlesi (`appsettings.json` → `ConnectionStrings:DefaultConnection`) SQL Server LocalDB'yi (`(localdb)\mssqllocaldb`, veritabanı `MeyAkademiDb`) hedefler; farklı bir SQL Server kullanıyorsanız bu değeri güncelleyin.

`MeyAkademi.WebUI` **Development** ortamında açılışta bekleyen migration'ları otomatik uygular. Elle uygulamak veya yeni migration eklemek için:
```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/Infrastructure/MeyAkademi.Persistence --startup-project src/Presentation/MeyAkademi.WebUI
dotnet ef migrations add <MigrationAdi> --project src/Infrastructure/MeyAkademi.Persistence --startup-project src/Presentation/MeyAkademi.WebUI
```

### 3. Kurumsal Web Sitesini (`MeyAkademi.WebUI`) Çalıştırın
```bash
dotnet run --project src/Presentation/MeyAkademi.WebUI/MeyAkademi.WebUI.csproj --launch-profile http
```
* **Web Portalı Adresi:** `http://localhost:5124`
* İletişim formundan gönderilen mesajlar `ContactMessages` tablosuna kaydedilir.

### 4. Web API (`MeyAkademi.WebAPI`) Servisini Çalıştırın
WebAPI migration'ları otomatik uygulamaz; WebUI'yi henüz çalıştırmadıysanız önce veritabanını güncelleyin:
```bash
dotnet ef database update --project src/Infrastructure/MeyAkademi.Persistence --startup-project src/Presentation/MeyAkademi.WebAPI
```
Ardından API'yi başlatın:
```bash
dotnet run --project src/Presentation/MeyAkademi.WebAPI/MeyAkademi.WebAPI.csproj --launch-profile http
```
* **Health Check Endpoint:** `http://localhost:5139/api/health`
* **OpenAPI (JSON) Şeması:** `http://localhost:5139/openapi/v1.json`

#### CRUD Uç Noktaları
`departments`, `instructors`, `students`, `courses` ve `enrollments` kaynaklarının her biri aynı kalıbı izler:

| Metot | Yol | Açıklama |
|-------|-----|----------|
| `GET` | `/api/{kaynak}` | Tüm kayıtları listeler (`/api/enrollments?studentId=&courseId=` ile filtrelenebilir) |
| `GET` | `/api/{kaynak}/{id}` | Tek kaydı getirir |
| `POST` | `/api/{kaynak}` | Yeni kayıt oluşturur (`201 Created`) |
| `PUT` | `/api/{kaynak}/{id}` | Kaydı günceller |
| `DELETE` | `/api/{kaynak}/{id}` | Kaydı yumuşak siler (`IsDeleted = true`) |

Tüm yanıtlar `Result<T>` sarmalayıcısıyla döner; doğrulama hataları `400`, bulunamayan kayıtlar `404`, iş kuralı çakışmaları (mükerrer kod/e-posta, dolu kontenjan, bağlı kayıtları olan bir varlığı silme vb.) `409` durum kodunu kullanır. Örnek istekler için `MeyAkademi.WebAPI.http` dosyasına bakın.

### 5. Testleri Çalıştırın
```bash
dotnet test MeyAkademi.sln
```

---

## 🗺️ Yol Haritası (Gelecek Geliştirmeler)

- [x] **Domain & Persistence:** `Student`, `Instructor`, `Course`, `Department`, `Enrollment` varlıklarının modellenmesi ve Web API üzerinden CRUD uç noktaları (`AddAcademicEntities` migration'ı).
- [x] **EF Core Entegrasyonu:** `ApplicationDbContext`, Entity Configuration'ları, Generic Repository / Unit of Work implementasyonu ve ilk Migration'ın (`InitialCreate`) oluşturulması.
- [x] **İletişim Formu Kaydı:** `ContactMessage` varlığı ve WebUI ön kayıt formundan gelen mesajların veritabanına kaydedilmesi.
- [ ] **CQRS & MediatR / FluentValidation:** `Application` katmanında kullanım senaryolarının (Use Cases) ve doğrulama kurallarının yapılandırılması.
- [ ] **Kimlik Doğrulama & Yetkilendirme:** Öğrenci, Eğitmen ve Yönetici rolleri için JWT / ASP.NET Core Identity altyapısı.

---

## 📄 Lisans

Bu proje **MEY Akademi Eğitim Kurumları** için geliştirilmektedir. Tüm hakları saklıdır.
