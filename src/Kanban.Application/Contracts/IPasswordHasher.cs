namespace Kanban.Application.Contracts;

/// <summary>
/// Servicio externo de hashing de contrasenas. Se abstrae tras interfaz para poder mockearlo en las
/// pruebas del Handler (Principio I) y para que la misma implementacion sirva al calcular los hashes
/// del script semilla y al verificar en el login (FR-021).
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);

    bool Verify(string password, string passwordHash);
}
