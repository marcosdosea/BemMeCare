using Core;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace BemMeCareWeb.Models;

public class SelecaoAgendamentoViewModel
{
    [Display(Name = "Profissional")]
    [Range(1, uint.MaxValue, ErrorMessage = "Selecione um profissional.")]
    public uint IdProfissional { get; set; }

    [Display(Name = "Serviços")]
    [MinLength(1, ErrorMessage = "Selecione ao menos um serviço.")]
    public IEnumerable<uint> IdServicosSelecionados { get; set; } = new List<uint>();

    [Display(Name = "Data do Agendamento")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:dd/MM}", ApplyFormatInEditMode = false)]
    public DateOnly? DataDoAgendamento { get; set; }

    [Display(Name = "Horário")]
    [DataType(DataType.Time)]
    [DisplayFormat(DataFormatString = "{0:HH:mm}", ApplyFormatInEditMode = true)]
    public TimeOnly? HorarioAgendamento { get; set; }
}
