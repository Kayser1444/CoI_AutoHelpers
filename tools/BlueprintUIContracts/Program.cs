using CoI.AutoHelpers.BlueprintUI;
using Mafi;
using Mafi.Unity.UiToolkit.Library;
using UnityEngine.UIElements;

int checks = 0;
void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
    checks++;
}

var stat = new BookStat("ore").Set("5".AsLoc(), "Locked".AsLoc(), new ColorRgba(15));
var icon = stat.OfType<Icon>().Single();
Check(icon.Tint == new ColorRgba(15) && icon.Tip.Value == "Locked", "Missing tint or tooltip.");
stat.Set("2".AsLoc(), "Available".AsLoc());
Check(icon.Tint == null && icon.Tip.Value == "Available" && stat.OfType<Label>().Single().Text.Value == "2",
    "A reused stat retained its tint, count or tooltip.");

var dimensions = new BlueprintSizeSection("Size".AsLoc());
var values = dimensions.OfType<Row>().Single().OfType<BookStat>().ToArray();
string[] ReadSizes() => values.Select(v => v.OfType<Label>().Single().Text.Value).ToArray();
dimensions.SetSize((20, 12, 0), "Tiles".AsLoc(), "Flat".AsLoc());
Check(ReadSizes().SequenceEqual(["20 × 12", "0"]), "Zero span was lost or axes swapped.");
dimensions.SetSize(null, "Missing".AsLoc(), "Unknown".AsLoc());
Check(ReadSizes().SequenceEqual(["—", "—"]) && values[1].OfType<Icon>().Single().Tip.Value == "Unknown",
    "Missing geometry left stale values or hints.");
dimensions.SetSize((8, 24, 3), "New".AsLoc(), "Span".AsLoc());
Check(ReadSizes().SequenceEqual(["8 × 24", "3"]) && dimensions.OfType<Row>().Single().Count == 2,
    "The selected blueprint did not refresh in place.");

int opens = 0;
var requested = new List<int>();
BlueprintMoveControls RowFor(int index, int count) =>
    new(index, count, ("Move".AsLoc(), "Back".AsLoc(), "Next".AsLoc()), () => opens++, requested.Add);
var lone = RowFor(0, 1);
lone.Move.Click();
Check(opens == 1 && !lone.Earlier.Active && !lone.Later.Active, "Lone item should only allow a folder change.");
Check(!RowFor(0, 3).Earlier.Active && !RowFor(2, 3).Later.Active, "Invalid direction enabled at group edge.");
var middle = RowFor(1, 3);
middle.Earlier.Click();
middle.Later.Click();
Check(requested.SequenceEqual([0, 2]), "Arrows must request adjacent final positions.");
Check(middle.All(b => b.Extent == 30 && b.Children.Single().Extent == 100),
    "Buttons must be equally sized and request full-size icons.");

// Re-materialize every node on each visit. Equal names and fresh references must not affect identity.
// Root 0 contains source 1 and empty sibling 2. Source contains moving subtree 3 and empty child 4.
int?[] parents = [null, 0, 0, 1, 1, 3];
var destinations = new List<int>();
MovePicker<Folder> Picker(Folder? moving)
{
    var picker = new MovePicker<Folder>(new Folder(1), moving,
        f => parents[f.Id] is int id ? new Folder(id) : null,
        f => Enumerable.Range(0, parents.Length).Where(i => parents[i] == f.Id).Select(i => new Folder(i)),
        f => f.Id == 0 ? "Root" : "<b>Same</b>", (x, y) => x.Id == y.Id,
        ("Pick".AsLoc(), "Here".AsLoc(), "Cancel".AsLoc()), f => destinations.Add(f.Id));
    picker.Open();
    return picker;
}

var move = Picker(new Folder(3));
var items = move.Folders;
var caption = move.OfType<Label>().Single();
var onlyChild = items.OfType<ButtonIconText>().Single();
Check(!move.Confirm.Active && onlyChild.Label.Text.Value == "<b>Same</b>",
    "Moving folder must be omitted and same-name sibling retained.");
Check(!((TextElement)caption.RootElement).enableRichText && !((TextElement)onlyChild.Label.RootElement).enableRichText,
    "Folder names must be plain text.");
items.OfType<ButtonIcon>().Single().Click();
Check(move.Confirm.Active && caption.Text.Value == "Root" && !items.OfType<ButtonIcon>().Any(),
    "Root must be a valid destination without an Up button.");
items.OfType<ButtonIconText>().First().Click();
Check(!move.Confirm.Active && items.OfType<ButtonIconText>().Count() == 1, "Returning to source lost folder identity.");
items.OfType<ButtonIconText>().Single().Click();
Check(move.Confirm.Active && !items.OfType<ButtonIconText>().Any(), "Empty destination should be selectable.");
move.Confirm.Click();
move.Confirm.Click();
Check(!move.IsOpen && destinations.SequenceEqual([4]), "Confirmation must report the selected sibling once.");

var leaf = Picker(null);
Check(leaf.Folders.OfType<ButtonIconText>().Count() == 2, "A leaf should not exclude a folder.");
leaf.Folders.OfType<ButtonIcon>().Single().Click();
leaf.Folders.OfType<ButtonIconText>().Last().Click();
leaf.OfType<Row>().Single().OfType<ButtonText>().First().Click();
leaf.Confirm.Click();
var dismissed = Picker(null);
dismissed.Folders.OfType<ButtonIcon>().Single().Click();
dismissed.Close();
dismissed.Confirm.Click();
Check(!leaf.IsOpen && destinations.SequenceEqual([4]), "Cancel or dismissal reported a destination.");
Console.WriteLine($"PASS: {checks} offline blueprint control checks.");

sealed class Folder(int id)
{
    public int Id { get; } = id;
}
