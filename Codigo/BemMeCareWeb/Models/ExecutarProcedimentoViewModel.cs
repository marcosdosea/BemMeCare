using System.ComponentModel.DataAnnotations;

namespace BemMeCareWeb.Models;

public class ExecutarProcedimentoViewModel
{
    public uint IdAgendamento { get; set; }

    public string NomeCliente { get; set; } = string.Empty;

    public string NomesServicos { get; set; } = string.Empty;

    public DateTime DataHoraAtendimento { get; set; }

    [Display(Name = "Anotação")]
    [Required(ErrorMessage = "Registro está em branco")]
    [StringLength(100, ErrorMessage = "A anotação deve ter no máximo 100 caracteres.")]
    public string? Anotacao { get; set; }

    public IReadOnlyList<HistoricoAtendimentoViewModel> Historico { get; set; } = [];

    public IReadOnlyList<AnamneseLinkViewModel> Anamneses { get; set; } = [];
}

public class HistoricoAtendimentoViewModel
{
    public DateTime Data { get; set; }

    public string Servicos { get; set; } = string.Empty;

    public string? Anotacao { get; set; }
}

public class AnamneseLinkViewModel
{
    public string NomeServico { get; set; } = string.Empty;

    public string Link { get; set; } = string.Empty;
}