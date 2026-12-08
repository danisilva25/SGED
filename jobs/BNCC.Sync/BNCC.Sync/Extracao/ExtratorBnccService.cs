using BNCC.Sync.Agente;
using Domain.Mensagens;
using Infrastructure.Persistence;
using Infrastructure.RabbitMq;

namespace BNCC.Sync.Extracao;

public sealed class ExtratorBnccService(
    ProcessadorBncc processador,
    ControleProcessamentoBncc controle,
    RabbitMqOptions rabbitOptions)
{
    public async Task ExtrairAsync(
        int paginasPorLote,
        CancellationToken cancellationToken = default)
    {
        if (paginasPorLote < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(paginasPorLote),
                "O tamanho do lote deve ser positivo.");
        }

        await controle.InicializarAsync(
            processador.TotalPaginas,
            paginasPorLote,
            cancellationToken);

        await controle.RetomarAsync(
            processador.TotalPaginas,
            paginasPorLote,
            cancellationToken);

        var estado = await controle.ObterAsync(cancellationToken)
            ?? throw new InvalidOperationException(
                "Controle de processamento não encontrado.");

        if (estado.Status == "Concluido")
        {
            Console.WriteLine(
                "A extração BNCC já foi concluída anteriormente.");

            return;
        }

        await using var rabbit = await RabbitMqConnection.CreateAsync(
            rabbitOptions,
            cancellationToken);

        await using var canalPublicacao = await rabbit.CreateChannelAsync(
            rabbitOptions.Queue,
            cancellationToken);

        await using var canalConsumo = await rabbit.CreateChannelAsync(
            rabbitOptions.Queue,
            cancellationToken);

        var publicador = new RabbitMqPublisher(
            canalPublicacao,
            rabbitOptions.Queue);

        async Task ProcessarLoteAsync(
            int paginaInicial,
            int paginaFinal,
            CancellationToken ct)
        {
            var resultado = await processador.ProcessarLoteAsync(
                paginaInicial,
                paginaFinal,
                ct);

            await controle.RegistrarLoteAsync(
                paginaInicial,
                paginaFinal,
                resultado,
                processador.TotalPaginas,
                paginasPorLote,
                ct);

            Console.WriteLine(
                $"Lote {paginaInicial}-{paginaFinal} persistido no PostgreSQL.");
        }

        var consumidor = new RabbitMqConsumer(
            canalConsumo,
            rabbitOptions.Queue,
            controle,
            ProcessarLoteAsync,
            publicador);

        await publicador.PublicarAsync(
            new ExtrairLoteBncc(
                estado.PaginaInicial,
                estado.PaginaFinal),
            cancellationToken);

        Console.WriteLine(
            $"Iniciando extração da página " +
            $"{estado.PaginaInicial} até {estado.PaginaFinal}.");

        await consumidor.ConsumirAsync(cancellationToken);
    }
}
