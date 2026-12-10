using BemMeCareWeb.Models;
using Core.DTO;
using Mapster;

namespace BemMeCareWeb.Mappers;

public static class ResponderAnamneseMapper
{
    public static ResponderAnamneseViewModel ToViewModel(
        this IEnumerable<AnamneseServicoDTO> anamneses)
    {
        var listaAnamneses = anamneses.ToList();

        return new ResponderAnamneseViewModel
        {
            NomeProfissional = listaAnamneses[0].NomeProfissional,
            Formularios = listaAnamneses
                .Select(anamnese => anamnese.Adapt<AnamneseServicoViewModel>())
                .ToList()
        };
    }
}
