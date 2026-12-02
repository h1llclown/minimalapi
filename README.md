# MinimalApi

En .NET 10-demolösning med två körbara API-appar. Lösningen började som en övning i att dela endpointkod och modeller, och målbilden är att kunna lägga till ett tredje API utan att duplicera gemensamma kontrakt.

## Bakgrund och resonemang

- API:erna ska ha tydliga, separata ansvarsområden.
- Api1 behöver Items och läsning av Orders.
- Api2 behöver Products inklusive stock och full hantering av Orders.
- Ett Api3 ska kunna läggas till senare. Dess ansvarsområde är ännu inte bestämt.
- Modellerna/kontrakten ska vara samma för alla API:er, även Api3. De ska inte kopieras mellan API-projekten.
- De gemensamma kontrakten ska kunna versionshanteras så att en ändring inte oväntat bryter befintliga klienter eller API:er.
- Products är implementerad som en vanlig MVC-controller i det delade projektet. Övriga nuvarande resurser använder Minimal API.
- Swagger UI ska ge en gemensam plats att välja och utforska Api1 eller Api2.
- Ett gemensamt in-memory-repository har diskuterats. En singleton i ett klassbibliotek delas inte mellan Api1 och Api2, eftersom de körs i separata processer. Faktiskt delad in-memory-data kräver en central process/tjänst som äger lagret; datan försvinner fortfarande när den processen startas om.

## Nuvarande projekt

| Projekt | Ansvar |
| --- | --- |
| `Api1` | Items CRUD samt endast läsning av Orders |
| `Api2` | Products inklusive stock via MVC-controller samt full Orders-hantering via Minimal API |
| `Shared` | Modeller, endpointimplementationer och `DemoStore` |

`Shared` är i nuläget ett gemensamt kodprojekt. Det är inte ännu uppdelat i ett rent kontraktsprojekt och ett implementation-/infrastrukturprojekt. Modellerna finns i `Shared/Models.cs`.

### Endpoints

| API | Metod | Endpoint | Funktion |
| --- | --- | --- | --- |
| Api1 | GET | `/api/items` | Lista items |
| Api1 | GET | `/api/items/{id}` | Hämta item |
| Api1 | POST | `/api/items` | Skapa item |
| Api1 | PUT | `/api/items/{id}` | Uppdatera item |
| Api1 | DELETE | `/api/items/{id}` | Ta bort item |
| Api1 | GET | `/api/orders` | Lista ordrar |
| Api1 | GET | `/api/orders/{id}` | Hämta order |
| Api2 | GET | `/api/products` | Lista produkter och stock |
| Api2 | GET | `/api/products/{id}` | Hämta produkt |
| Api2 | POST | `/api/products` | Skapa produkt |
| Api2 | PUT | `/api/products/{id}` | Uppdatera produkt |
| Api2 | PATCH | `/api/products/{id}/stock` | Sätt stock |
| Api2 | DELETE | `/api/products/{id}` | Ta bort produkt |
| Api2 | GET, POST | `/api/orders` | Lista eller skapa order |
| Api2 | GET, PUT, DELETE | `/api/orders/{id}` | Hämta, uppdatera eller ta bort order |

## Målbild för delade kontrakt och versioner

När Api3 tillkommer bör gemensamma API-modeller flyttas till ett separat, lättviktigt projekt, till exempel `Contracts`. API-projekten kan då referera till samma kontrakt utan att behöva ta beroenden på controllers, endpointmappningar eller datalager.

Kontraktsversioner och API-versioner är närliggande men separata beslut:

- **Kontraktsversion** beskriver en versionerad .NET-assembly eller ett NuGet-paket som API-projekt kompilerar mot.
- **API-version** beskriver vilket HTTP-kontrakt en konsument använder, exempelvis `/api/v1/...` och `/api/v2/...`.

Föreslagen kompatibilitetsregel:

1. Behåll befintliga fält och beteenden i en redan publicerad major-version.
2. Lägg till bakåtkompatibla, valfria fält inom samma major-version när det är säkert.
3. Gör brytande ändringar i en ny major-version, med parallell support av föregående version under en övergångstid.
4. Versionera och dokumentera OpenAPI-specifikationerna så att Swagger visar varje aktiv API-version tydligt.

Detta är en föreslagen riktning, inte ännu införd versionering. Det behöver beslutas om versionering ska ske med URL, header eller båda, samt hur länge gamla versioner ska stödjas.

## Data och repository

`DemoStore` är registrerad som singleton i varje API-app och lagrar data i `ConcurrentDictionary`. Det innebär:

- Api1 och Api2 har varsin instans och ser inte varandras skrivningar.
- Datan återställs vid omstart.
- Flera instanser av samma API delar inte automatiskt data.
- `ConcurrentDictionary` gör inte flerstegsoperationer, exempelvis kontroll av stock följt av orderläggning, atomära.

Om flera separata API-processer måste se samma data finns två rimliga riktningar:

1. Ett gemensamt beständigt datalager, till exempel en databas. Detta passar för data som ska överleva omstarter.
2. En separat repository-/datatjänst som äger ett in-memory-lager och som API:erna anropar. Detta delar data mellan processerna men ger ingen beständighet och tjänsten blir en gemensam runtime-beroendepunkt.

Ett klassbibliotek med en singleton är inte tillräckligt för att dela runtime-data mellan separata processer.

## Swagger

Öppna `http://localhost:5077/swagger` för den gemensamma Swagger-portalen. Välj API i listan högst upp. Api1 och Api2 exponerar sina OpenAPI-specifikationer på `/swagger/v1/swagger.json`.

Api2 tillåter anrop från Swagger-portalen på Api1:s standardadresser via CORS i Development. Om portarna ändras behöver `Swagger:Apis` i `Api1/appsettings.Development.json` och `Cors:AllowedOrigins` i `Api2/appsettings.Development.json` uppdateras. Portalens Api2-adress är konfigurerad för HTTP-profilen.

## Köra och bygga

Kör apparna i separata terminaler:

```powershell
dotnet run --project Api1
dotnet run --project Api2
```

Api1 lyssnar på `http://localhost:5077` och Api2 på `http://localhost:5091` med standardprofilerna.

Bygg hela lösningen:

```powershell
dotnet build MinimalApi.slnx
```

## Nästa arkitekturbeslut

- Vilket ansvarsområde Api3 ska få.
- Om `Contracts` ska bli ett separat projekt och hur dess paket/assembly-versioner ska hanteras.
- Vilken HTTP-versioneringsstrategi API:erna ska använda och vilka kontraktsversioner som ska stödjas parallellt.
- Om data ska delas genom ett beständigt datalager eller en separat in-memory-tjänst.
- Om Swagger-portalen ska fortsätta ligga i Api1 eller flyttas till en separat portal.
