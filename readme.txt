# Dynamic Configuration System

Dinamik konfigürasyon yönetimi için geliştirilmiş, .NET 8 tabanlı bir sistem. Bu sistem, uygulama yeniden başlatma gerektirmeden konfigürasyonları yönetmenizi sağlar.

## Özellikler

- **Dinamik Konfigürasyon Yönetimi**: Uygulama yeniden başlatma gerektirmeden konfigürasyon güncelleme
- **Çoklu Depolama Desteği**: InMemory, MongoDB, Redis, SQL Server seçenekleri
- **Olay Tabanlı Mimari**: RabbitMQ ile mesajlaşma desteği
- **Web Arayüzü**: Konfigürasyon yönetimi için kullanıcı dostu arayüz
- **RESTful API**: Programatik erişim için API desteği
- **Thread-Safe**: Eşzamanlılık sorunlarına karşı korumalı yapı
- **Validasyon**: Tip ve değer doğrulama
- **Önbellekleme**: Performans için konfigürasyon önbelleği
- **Docker Desteği**: Konteyner ortamlarında kolay çalıştırma

## Mimarı

┌─────────────────────────────────────────────────────────────────┐
│ DynamicConfiguration.WebApi │
│ ┌─────────────┐ ┌──────────────┐ ┌─────────────────┐ │
│ │ Controllers │ │ Views │ │ Program.cs │ │
│ └─────────────┘ └──────────────┘ └─────────────────┘ │
└─────────────────────────────────────────────────────────────────┘
│
▼
┌─────────────────────────────────────────────────────────────────┐
│ DynamicConfiguration.Core │
│ ┌─────────────┐ ┌──────────────┐ ┌─────────────────┐ │
│ │ Models │ │Repositories │ │ Configuration │ │
│ └─────────────┘ └──────────────┘ │ Reader │ │
│ ┌─────────────┐ ┌──────────────┐ └─────────────────┘ │
│ │ Cache │ │ Messaging │ │
│ └─────────────┘ └──────────────┘ │
│ ┌─────────────┐ │
│ │ Validation │ │
│ └─────────────┘ │
└─────────────────────────────────────────────────────────────────┘
│
▼
┌─────────────────────────────────────────────────────────────────┐
│ Storage Layer │
│ ┌─────────────┐ ┌──────────────┐ ┌─────────────────┐ │
│ │ MongoDB │ │ Redis │ │ SQL Server │ │
│ └─────────────┘ └──────────────┘ └─────────────────┘ │
│ ┌─────────────┐ │
│ │ InMemory │ │
│ └─────────────┘ │
└─────────────────────────────────────────────────────────────────┘
│
▼
┌─────────────────────────────────────────────────────────────────┐
│ Message Broker │
│ ┌─────────────────────────────────────────────────────────────┐ │
│ │ RabbitMQ │ │
│ └─────────────────────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────────────────────┘



## Kurulum

### Gereksinimler

- .NET 8 SDK
- Docker ve Docker Compose
- MongoDB (opsiyonel, Docker ile çalıştırılabilir)
- RabbitMQ (opsiyonel, Docker ile çalıştırılır)

### Docker ile Kurulum

1. Projeyi klonlayın:
   ```bash
   git clone <repository-url>
   cd DynamicConfiguration



2. Docker Compose ile tüm servisleri başlatın:

docker-compose up -d

3. Servislerin çalıştığını doğrulayın:

docker-compose ps

Manuel Kurulum
MongoDB'yi kurun ve başlatın:

# Docker ile
docker run -d -p 27017:27017 --name mongodb mongo:6.0

# Veya yerel kurulum
# MongoDB'yi resmi sitesinden indirip kurun


# Docker ile
docker run -d -p 27017:27017 --name mongodb mongo:6.0

# Veya yerel kurulum
# MongoDB'yi resmi sitesinden indirip kurun

2. RabbitMQ'yi kurun ve başlatın:

# Docker ile
docker run -d -p 5672:5672 -p 15672:15672 --name rabbitmq rabbitmq:3.12-management

# Veya yerel kurulum
# RabbitMQ'yi resmi sitesinden indirip kurun

3. Projeyi derleyin:
dotnet build

4. Web API projesini çalıştırın:
cd DynamicConfiguration.WebApi
dotnet run

Kullanım
Web Arayüzü
Tarayıcınızda http://localhost:5000 adresini açın
Uygulama adı girin (örn: "SERVICE-A")
"Load" butonuna tıklayarak konfigürasyonları yükleyin
Yeni konfigürasyon eklemek, düzenlemek veya silmek için arayüzü kullanın
API Kullanımı
Konfigürasyonları Listeleme
curl -X GET "http://localhost:5000/api/configuration?applicationName=SERVICE-A" -H "accept: text/plain"

Yeni Konfigürasyon Ekleme

curl -X POST "http://localhost:5000/api/configuration" \
-H "accept: text/plain" \
-H "Content-Type: application/json" \
-d '{
  "name": "NewSetting",
  "type": "string",
  "value": "NewValue",
  "isActive": true,
  "applicationName": "SERVICE-A"
}'

Konfigürasyon Güncelleme

curl -X PUT "http://localhost:5000/api/configuration/1" \
-H "accept: text/plain" \
-H "Content-Type: application/json" \
-d '{
  "id": 1,
  "name": "UpdatedSetting",
  "type": "string",
  "value": "UpdatedValue",
  "isActive": true,
  "applicationName": "SERVICE-A"
}'

Konfigürasyon Silme


curl -X DELETE "http://localhost:5000/api/configuration/1" -H "accept: text/plain"

Kod Kullanımı
ConfigurationReader Kullanımı

using DynamicConfiguration.Core;

// ConfigurationReader oluşturma
var configurationReader = ConfigurationReaderFactory.Create(
    "MyApplication",
    "mongodb://localhost:27017/DynamicConfiguration",
    30000, // 30 saniyede bir yenile
    StorageType.MongoDb
);

// ConfigurationReader'ı başlatma
configurationReader.Start();

// Konfigürasyon değeri okuma
var siteName = configurationReader.GetValue<string>("SiteName");
var maxItems = configurationReader.GetValue<int>("MaxItems");
var featureEnabled = configurationReader.GetValue<bool>("FeatureEnabled");

// Uygulama kapatılırken
configurationReader.Stop();

Yapılandırma
appsettings.json

{
  "ConnectionStrings": {
    "DefaultConnection": "mongodb://localhost:27017/DynamicConfiguration",
    "RabbitMQ": "amqp://guest:guest@localhost:5672/"
  },
  "StorageType": "MongoDb",
  "RefreshTimerIntervalInMs": "30000",
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "DynamicConfiguration.Core": "Debug"
    }
  },
  "AllowedHosts": "*"
}

Ortam Değişkenleri
ConnectionStrings__DefaultConnection: Veritabanı bağlantı dizesi
ConnectionStrings__RabbitMQ: RabbitMQ bağlantı dizesi
StorageType: Depolama tipi (InMemory, MongoDb, Redis, MsSql)
RefreshTimerIntervalInMs: Yenileme aralığı (milisaniye)
Test
Birim Testleri

cd DynamicConfiguration.Tests
dotnet test

Entegrasyon Testleri

# Docker ile
docker-compose exec dynamic-config-api dotnet test

# Manuel olarak
cd DynamicConfiguration.WebApi
dotnet test

Dağıtım
Docker ile Dağıtım

# Docker imajını oluşturun
docker build -t dynamic-config-api -f DynamicConfiguration.WebApi/Dockerfile .

# Docker Compose ile çalıştırın
docker-compose up -d

Kubernetes ile Dağıtım

# Kubernetes manifest'lerini uygulayın
kubectl apply -f k8s/

Performans
Önbellekleme
Konfigürasyonlar bellekte önbelleğe alınır, bu sayede veritabanına sürekli erişim önlenir. Önbellek belirli aralıklarla yenilenir.

Eşzamanlılık
Tüm repository ve cache sınıfları thread-safe olarak tasarlanmıştır. ReaderWriterLockSlim kullanılarak okuma ve yazma işlemleri optimize edilmiştir.

Olay Tabanlı Mimari
Konfigürasyon güncellemeleri RabbitMQ üzerinden olay olarak yayınlanır, bu sayede birden fazla uygulama anında haberdar olur.

Hata Ayıklama
Log Seviyeleri
Information: Genel bilgiler
Debug: Detaylı hata ayıklama bilgileri
Warning: Uyarılar
Error: Hatalar
Yaygın Sorunlar
MongoDB Bağlantı Hatası
MongoDB'nin çalıştığından emin olun
Bağlantı dizesini kontrol edin
RabbitMQ Bağlantı Hatası
RabbitMQ'nun çalıştığından emin olun
Bağlantı dizesini kontrol edin
Konfigürasyon Değerleri Güncellenmiyor
RefreshTimerIntervalInMs değerini kontrol edin
Uygulama loglarını kontrol edin
Katkıda Bulunma
Projeyi fork'layın
Yeni bir branch oluşturun (git checkout -b feature/AmazingFeature)
Değişikliklerinizi commit'leyin (git commit -m 'Add some AmazingFeature')
Branch'i push'layın (git push origin feature/AmazingFeature)
Bir Pull Request açın
Lisans
Bu proje MIT Lisansı altında dağıtılmaktadır. Daha fazla bilgi için LICENSE dosyasına bakın.

İletişim
Sorularınız için issues sayfasını kullanabilirsiniz.

Değişiklik Geçmişi
1.0.0 (2023-10-15)
İlk sürüm
Temel konfigürasyon yönetimi özellikleri
Web arayüzü ve API desteği
Docker desteği