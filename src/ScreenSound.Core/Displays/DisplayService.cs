namespace ScreenSound.Core.Displays;

public class DisplayNotFoundException(string id) : Exception($"Tela não encontrada: {id}");

public class DisplayService(IDisplayApi api)
{
    public IReadOnlyList<DisplayInfo> List(bool includeVirtual = false) =>
        api.QueryAll().Where(d => includeVirtual || !d.IsVirtual).ToList();

    public void Activate(string id)
    {
        if (Find(id).IsActive) return;
        api.Activate(id);
    }

    public void Deactivate(string id)
    {
        var all = api.QueryAll();
        var target = Find(all, id);
        if (!target.IsActive) return;

        var otherActive = all.Where(d => d.IsActive && d.Id != id).ToList();
        if (otherActive.Count == 0)
            throw new InvalidOperationException("Não é possível desativar a última tela ativa.");

        if (target.IsPrimary)
        {
            var heir = otherActive.FirstOrDefault(d => !d.IsVirtual) ?? otherActive[0];
            api.SetPrimary(heir.Id);
        }
        api.Deactivate(id);
    }

    public void SetPrimary(string id)
    {
        var target = Find(id);
        if (!target.IsActive)
            throw new InvalidOperationException("Só uma tela ativa pode ser a principal.");
        if (target.IsPrimary) return;
        api.SetPrimary(id);
    }

    private DisplayInfo Find(string id) => Find(api.QueryAll(), id);

    private static DisplayInfo Find(IReadOnlyList<DisplayInfo> all, string id) =>
        all.FirstOrDefault(d => d.Id == id) ?? throw new DisplayNotFoundException(id);
}
