using System.Security.Cryptography;
using System.Text;
using MySqlConnector;

namespace SI_Andrey_Teodoro_2026.Data;

public static class MigracoesBanco
{
    private const string SqlTabelaControle = @"CREATE TABLE IF NOT EXISTS migracoes_aplicadas (
  id          INT          AUTO_INCREMENT PRIMARY KEY,
  arquivo     VARCHAR(255) NOT NULL UNIQUE,
  checksum    CHAR(64)     NOT NULL,
  aplicado_em DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB";

    public static async Task<bool> AplicarAsync(IConfiguration configuration, ILogger logger)
    {
        var pasta = Path.Combine(AppContext.BaseDirectory, "Data", "Migrations");
        var arquivos = Directory.Exists(pasta)
            ? Directory.GetFiles(pasta, "*.sql").OrderBy(Path.GetFileName, StringComparer.Ordinal).ToList()
            : new List<string>();

        var etapa = "tabela de controle migracoes_aplicadas";
        try
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("String de conexão 'DefaultConnection' não encontrada.");
            var builder = new MySqlConnectionStringBuilder(connectionString) { AllowUserVariables = true };

            await using var conexao = new MySqlConnection(builder.ConnectionString);
            await conexao.OpenAsync();
            await ExecutarAsync(conexao, SqlTabelaControle);

            var aplicadas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            await using (var consulta = new MySqlCommand("SELECT arquivo, checksum FROM migracoes_aplicadas", conexao))
            await using (var leitor = await consulta.ExecuteReaderAsync())
            {
                while (await leitor.ReadAsync())
                    aplicadas[leitor.GetString(0)] = leitor.GetString(1);
            }

            var quantidadeAplicada = 0;
            foreach (var caminho in arquivos)
            {
                var arquivo = Path.GetFileName(caminho);
                etapa = $"arquivo {arquivo}";
                var conteudo = (await File.ReadAllTextAsync(caminho)).Replace("\r\n", "\n");
                var checksum = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(conteudo)));

                if (aplicadas.TryGetValue(arquivo, out var checksumRegistrado))
                {
                    if (!string.Equals(checksumRegistrado, checksum, StringComparison.OrdinalIgnoreCase))
                        logger.LogWarning("Migration {Arquivo} já foi aplicada, mas o conteúdo foi alterado depois (checksum diferente). Ela NÃO será reaplicada; crie uma nova migration para a mudança.", arquivo);
                    continue;
                }

                logger.LogInformation("Aplicando migration {Arquivo}...", arquivo);
                if (!string.IsNullOrWhiteSpace(conteudo))
                    await ExecutarAsync(conexao, conteudo);

                await using var registro = new MySqlCommand(
                    "INSERT INTO migracoes_aplicadas (arquivo, checksum, aplicado_em) VALUES (@arquivo, @checksum, NOW())", conexao);
                registro.Parameters.AddWithValue("@arquivo", arquivo);
                registro.Parameters.AddWithValue("@checksum", checksum);
                await registro.ExecuteNonQueryAsync();

                quantidadeAplicada++;
                logger.LogInformation("Migration {Arquivo} aplicada.", arquivo);
            }

            logger.LogInformation("Migrations: {Aplicadas} aplicada(s) agora, {Total} arquivo(s) na pasta.", quantidadeAplicada, arquivos.Count);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogCritical(ex, "FALHA NA MIGRATION ({Etapa}): {Erro}. O sistema NÃO foi iniciado. Corrija o problema e inicie novamente.", etapa, ex.Message);
            return false;
        }
    }

    private static async Task ExecutarAsync(MySqlConnection conexao, string sql)
    {
        await using var comando = new MySqlCommand(sql, conexao) { CommandTimeout = 600 };
        await comando.ExecuteNonQueryAsync();
    }
}
