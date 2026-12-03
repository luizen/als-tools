using AlsTools.Core.Config;
using Raven.Client.Documents;
using Raven.Client.Documents.Indexes;
using Raven.Embedded;

namespace AlsTools.Infrastructure;

public class EmbeddedDatabaseContext
{
    private readonly ILogger<EmbeddedDatabaseContext> logger;
    private readonly IOptions<DbOptions> options;
    private bool isInitialized = false;
    private IDocumentStore? documentStore;

    public IDocumentStore DocumentStore
    {
        get
        {
            if (!isInitialized)
                throw new InvalidOperationException("It is not possible to get the DocumentStore because the Embedded DB Server has not been started yet.");

            documentStore ??= EmbeddedServer.Instance.GetDocumentStore(options.Value.DocumentStoreName);

            return documentStore;
        }
    }

    public EmbeddedDatabaseContext(ILogger<EmbeddedDatabaseContext> logger, IOptions<DbOptions> options)
    {
        this.logger = logger;
        this.options = options;
    }

    public void Initialize()
    {
        logger.LogDebug("Starting database server...");

        EmbeddedServer.Instance.StartServer(new ServerOptions
        {
            ServerUrl = options.Value.ServerUrl,
            DataDirectory = Path.Combine(AppContext.BaseDirectory, options.Value.DataLocation),
            Licensing = BuildLicensingOptions()
        });

        isInitialized = true;

        DeployAllIndexes();
    }

    private ServerOptions.LicensingOptions BuildLicensingOptions()
    {
        var licensing = new ServerOptions.LicensingOptions
        {
            EulaAccepted = options.Value.EulaAccepted
        };

        if (string.IsNullOrWhiteSpace(options.Value.LicensePath))
        {
            logger.LogInformation("No RavenDB license configured. Starting the database server without a license.");
            return licensing;
        }

        var licenseFullPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, options.Value.LicensePath));

        if (!File.Exists(licenseFullPath))
        {
            logger.LogWarning("RavenDB license file not found at {@LicensePath}. Starting the database server without a license.", licenseFullPath);
            return licensing;
        }

        logger.LogDebug("Using RavenDB license file: {@LicensePath}", licenseFullPath);
        licensing.LicensePath = licenseFullPath;

        return licensing;
    }

    private void DeployAllIndexes()
    {
        logger.LogDebug("Deploying database indexes...");

        // If an index already exists, it is ignored
        IndexCreation.CreateIndexes(typeof(EmbeddedDatabaseContext).Assembly, DocumentStore);
    }
}
