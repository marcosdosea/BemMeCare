using BemMeCareWeb.Models;
using Core.DTO;
using Mapster;

namespace BemMeCareWeb.Mappers;

public static class ResponderAnamneseMapper
{
    public static ResponderAnamneseViewModel ToViewModel(this AnamneseServicoDTO anamnese)
    {
        return anamnese.Adapt<ResponderAnamneseViewModel>();
    }
}
