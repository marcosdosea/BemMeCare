using System.ComponentModel.DataAnnotations;

namespace BemMeCareWeb.Models;

public class AgendamentoHorarioViewModel
{
    public SelecaoAgendamentoViewModel Selecao { get; set; } = new();

    [Display(Name = "Profissional")]
    public string NomeProfissional { get; set; } = string.Empty;

    [Display(Name = "Horários Disponíveis")]
    public IEnumerable<TimeOnly> Horarios { get; set; } = [];

    public string Mensagem { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    public DateOnly DataLimiteInferior { get; set; }
}
