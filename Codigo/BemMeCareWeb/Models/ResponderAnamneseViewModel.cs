using System.ComponentModel.DataAnnotations;

namespace BemMeCareWeb.Models;

public class ResponderAnamneseViewModel
{
    [Display(Name = "Serviço")]
    public uint IdServico { get; set; }

    [Display(Name = "Serviço")]
    public string NomeServico { get; set; } = string.Empty;

    [Display(Name = "Profissional")]
    public string NomeProfissional { get; set; } = string.Empty;

    [Display(Name = "Link da anamnese")]
    [Url(ErrorMessage = "O link da anamnese deve ser uma URL válida.")]
    public string UrlFormulario { get; set; } = string.Empty;
}
