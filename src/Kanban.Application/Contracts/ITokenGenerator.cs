using Kanban.Domain.Entities;

namespace Kanban.Application.Contracts;

/// <summary>
/// Emisor del token de sesion. Abstraido tras interfaz para poder sustituirlo en pruebas sin
/// depender de la configuracion real de firma.
/// </summary>
public interface ITokenGenerator
{
    AccessToken Generate(Usuario usuario);
}
