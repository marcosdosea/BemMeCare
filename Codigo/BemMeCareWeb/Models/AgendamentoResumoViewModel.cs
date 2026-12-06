using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace BemMeCareWeb.Models;

public class AgendamentoResumoViewModel
{
    public SelecaoAgendamentoViewModel Selecao { get; set; } = new();
    public string NomeProfissional { get; set; } = string.Empty;
    public IEnumerable<ServicoProfissionalItemViewModel> Servicos { get; set; } = [];

    [DataType(DataType.Currency)]
    [DisplayFormat(DataFormatString = "{0:C2}")]
    public decimal PrecoTotal { get; set; }

    public uint DuracaoTotalEmMinutos { get; set; }
    public TimeOnly HorarioAtendimento { get; set; }

    public TimeOnly HorarioTermino => HorarioAtendimento.AddMinutes(DuracaoTotalEmMinutos);
    public string PeriodoAtendimento => $"{HorarioAtendimento:HH:mm}-{HorarioTermino:HH:mm}";
    public string PrecoTotalFormatado => PrecoTotal.ToString("C2", CultureInfo.GetCultureInfo("pt-BR"));
}
