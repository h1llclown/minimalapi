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
| `Shared` | Endpointimplementationer, Swagger-konfiguration och `DemoStore` |

`Contracts` innehåller de publika, delade modelltyperna i namnrymden `Contracts.V1`. `Shared` innehåller implementationer och använder `Contracts` via en projektreferens. Nya kontraktsversioner kan läggas sida vid sida, till exempel `Contracts.V2`, när ett inkompatibelt kontrakt behövs.

## Arkitektur just nu

```mermaid
flowchart LR
    Client[API-klient]
    Portal[Swagger UI<br/>Api1]

    subgraph Api1Process[Api1-process]
        Api1[Api1<br/>Items + läsning av Orders]
        Store1[(DemoStore<br/>egen in-memory-instans)]
    end

    subgraph Api2Process[Api2-process]
        Api2[Api2<br/>Products + Orders]
        Store2[(DemoStore<br/>egen in-memory-instans)]
    end

    Shared[Shared<br/>endpointkod + Swagger-konfiguration]
    Contracts[Contracts<br/>V1-modeller]
    Api3[Api3<br/>framtida]

    Client --> Api1
    Client --> Api2
    Portal -. väljer OpenAPI-specifikation .-> Api1
    Portal -. väljer OpenAPI-specifikation .-> Api2
    Api1 --> Shared
    Api2 --> Shared
    Api1 --> Contracts
    Api2 --> Contracts
    Shared --> Contracts
    Api1 --> Store1
    Api2 --> Store2
    Api3 -. kan referera till .-> Contracts
```

Api1 och Api2 körs som separata processer. Deras `DemoStore`-instanser är därför åtskilda och delar inte data. Api3 är en målbild, inte ett projekt som finns ännu. Det kan referera till `Contracts` utan att behöva använda `Shared`.

### Endpoints

| API | Metod | Endpoint | Funktion |
| --- | --- | --- | --- |
| Api1 | GET | `/api/v1/items` | Lista items |
| Api1 | GET | `/api/v1/items/{id}` | Hämta item |
| Api1 | POST | `/api/v1/items` | Skapa item |
| Api1 | PUT | `/api/v1/items/{id}` | Uppdatera item |
| Api1 | DELETE | `/api/v1/items/{id}` | Ta bort item |
| Api1 | GET | `/api/v1/orders` | Lista ordrar |
| Api1 | GET | `/api/v1/orders/{id}` | Hämta order |
| Api2 | GET | `/api/v1/products` | Lista produkter och stock |
| Api2 | GET | `/api/v1/products/{id}` | Hämta produkt |
| Api2 | POST | `/api/v1/products` | Skapa produkt |
| Api2 | PUT | `/api/v1/products/{id}` | Uppdatera produkt |
| Api2 | PATCH | `/api/v1/products/{id}/stock` | Sätt stock |
| Api2 | DELETE | `/api/v1/products/{id}` | Ta bort produkt |
| Api2 | GET, POST | `/api/v1/orders` | Lista eller skapa order |
| Api2 | GET, PUT, DELETE | `/api/v1/orders/{id}` | Hämta, uppdatera eller ta bort order |

## Målbild för delade kontrakt och versioner

Alla API-projekt kan referera direkt till det separata, lättviktiga `Contracts`-projektet utan att ta beroenden på controllers, endpointmappningar eller datalager.

Kontraktsversioner och API-versioner är närliggande men separata beslut:

- **Kontraktsversion** beskriver en versionerad .NET-assembly eller ett NuGet-paket som API-projekt kompilerar mot.
- **API-version** beskriver vilket HTTP-kontrakt en konsument använder. Versionen anges i URL:en, exempelvis `/api/v1/...` och `/api/v2/...`. Alla nuvarande resursroutes använder `/api/v1`.

Föreslagen kompatibilitetsregel:

1. Behåll befintliga fält och beteenden i en redan publicerad major-version.
2. Lägg till bakåtkompatibla, valfria fält inom samma major-version när det är säkert.
3. Gör brytande ändringar i en ny major-version, med parallell support av föregående version under en övergångstid.
4. Versionera och dokumentera OpenAPI-specifikationerna så att Swagger visar varje aktiv API-version tydligt.

URL-versionering är införd för v1. Vid en inkompatibel ändring läggs en ny routeversion och ett nytt kontraktsnamespace till, exempelvis `/api/v2/...` och `Contracts.V2`, samtidigt som v1 kan fortsätta fungera under en övergångstid. Hur länge äldre versioner ska stödjas behöver beslutas när v2 blir aktuell.

## Autentisering och policies per app

Api1, Api2 och ett framtida Api3 kan ha olika autentiseringsinställningar och authorization policies, trots att de använder samma `Contracts`-modeller. Policyregistrering och autentiseringskonfiguration hör hemma i respektive API-app, exempelvis i dess `Program.cs` och appsettings, inte i `Contracts`.

Om endpointimplementation delas via `Shared` kan den ange ett stabilt policynamn som endpointen kräver. Varje app registrerar sedan det namnet med sina egna krav. Exempelvis kan `OrdersRead` i Api1 kräva en roll och samma policynamn i Api2 kräva ett scope. Alternativt kan API:erna använda olika policynamn om deras behörighetsregler ska skilja sig även i endpointdeklarationen. Controller-actions kan använda `[Authorize(Policy = "...")]` och Minimal API-routes `.RequireAuthorization("...")`.

En policy är inte autentisering i sig. Varje app måste även konfigurera en lämplig autentiseringsmetod och middleware i ordningen `UseAuthentication()` före `UseAuthorization()`. API:erna har för närvarande ingen sådan konfiguration; policies är dokumenterad målbild, inte aktivt åtkomstskydd.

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
- Hur kontraktsprojektets NuGet-/assembly-versioner ska hanteras om det publiceras som ett paket.
- Hur länge gamla URL- och kontraktsversioner ska stödjas när nya versioner släpps.
- Om data ska delas genom ett beständigt datalager eller en separat in-memory-tjänst.
- Om Swagger-portalen ska fortsätta ligga i Api1 eller flyttas till en separat portal.
