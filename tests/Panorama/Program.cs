using CS2_SimpleAdmin;
using System.Xml.Linq;

var layout = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "layout.xml"));
var panels = layout.Descendants().Where(x => x.Attribute("id") != null).ToDictionary(x => x.Attribute("id")!.Value);
void Check(bool valid, string message)
{
    if (!valid) throw new InvalidOperationException(message);
}

foreach (var id in "aaWindow aaBody aaPrompt aaPaging aaClose aaBack aaHome aaNext aaPrev aaAccept aaCancel aaMap aaPlayers aaUser aaBots aaHumans aaTitle aaSection aaBackText aaHomeText aaPage aaEmpty aaQuestion aaDetail aaYes aaNo".Split(' '))
    Check(panels.ContainsKey(id), id);

foreach (var name in new[] { "Back", "Home" })
{
    var button = panels["aa" + name];
    Check(button.Descendants().Any(x => (string?)x.Attribute("class") == $"NavIcon {name}Icon"), name);
    Check(button.Descendants().All(x => (string?)x.Attribute("hittest") == "false"), $"Clickable {name}");
    Check(panels[$"aa{name}Text"].Ancestors().Contains(button), $"Label {name}");
}

for (int i = 0; i < PanoramaPage.Size; i++)
{
    var button = panels[$"aaPick{i}"];
    Check(button.Name == "Button", $"Button {i}");
    foreach (var prefix in new[] {"aaName", "aaNumber", "aaIcon", "aaMark"})
        Check(panels[prefix + i].Parent == button, prefix);
}

for (int count = 0; count <= 129; count++)
{
    var selected = new List<int>();
    for (int page = 0; page < PanoramaPage.Count(count); page++)
    for (int row = 0; row < PanoramaPage.Size; row++)
    {
        var index = PanoramaPage.Index($"aaPick{row}", page, count);
        if (index >= 0) selected.Add(index);
    }
    Check(selected.SequenceEqual(Enumerable.Range(0,count)), $"Coverage {count}");
    Check(PanoramaPage.Index("aaPick0", PanoramaPage.Count(count), count) == -1, "Page overflow");
}
foreach (string? invalid in new[] {null, "", "aaPick", "aaPick8", "aaPick00", "aaPick/", "aaPickA", "aaHome", "listPick0"})
    Check(PanoramaPage.Index(invalid, 0, 40) == -1, "Invalid button");
Check(PanoramaPage.Index("aaPick0", -1, 8) == -1, "Negative page");
Console.WriteLine("Layout, paging and input checks passed.");
MapTests.Run();
