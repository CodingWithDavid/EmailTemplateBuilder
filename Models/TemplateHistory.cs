namespace Tokens.Models;

public sealed record TemplateSnapshot(string Subject, string Body);

public sealed class TemplateHistory
{
    private readonly Stack<TemplateSnapshot> _undo = new();
    private readonly Stack<TemplateSnapshot> _redo = new();
    private TemplateSnapshot _current;

    public TemplateHistory(TemplateSnapshot initial)
    {
        _current = initial;
    }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;

    public void Record(TemplateSnapshot next)
    {
        if (next == _current)
        {
            return;
        }

        _undo.Push(_current);
        _current = next;
        _redo.Clear();
    }

    public TemplateSnapshot? Undo()
    {
        if (_undo.Count == 0)
        {
            return null;
        }

        _redo.Push(_current);
        _current = _undo.Pop();
        return _current;
    }

    public TemplateSnapshot? Redo()
    {
        if (_redo.Count == 0)
        {
            return null;
        }

        _undo.Push(_current);
        _current = _redo.Pop();
        return _current;
    }
}
