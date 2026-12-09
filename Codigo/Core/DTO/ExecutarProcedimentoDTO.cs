namespace Core.DTO;

public class ExecutarProcedimentoDTO
{
    public uint IdAgendamento { get; set; }

    public uint IdProfissional { get; set; }

    public IEnumerable<uint> IdsServicos { get; set; } = [];

    public string NomeCliente { get; set; } = string.Empty;

    public string NomesServicos { get; set; } = string.Empty;

    public DateTime DataHoraAtendimento { get; set; }

    public string? Observacoes { get; set; }

    public IEnumerable<HistoricoAtendimentoDTO> Historico { get; set; } = [];
}

public class HistoricoAtendimentoDTO
{
    public DateTime Data { get; set; }

    public string Servicos { get; set; } = string.Empty;

    public string? Anotacao { get; set; }
}