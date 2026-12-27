using UnityEngine.UIElements;

namespace Awakening.UI
{
    /// <summary>Keep a private draft through sheet rebuilds until the storage generation is durable.</summary>
    internal sealed class PlaytestComment
    {
        string _draft = "";
        long? _generation;

        internal void Show(GameController game, Stack content)
        {
            if (!game.Lab.CanComment() && !(_generation.HasValue && game.Lab.Confirmed)) return;
            content.Add(SheetUI.Body("Optional comment to GTC (up to 1,000 characters). Please omit personal details.", 15, Palette.Muted));
            var comment = SheetUI.Field("What stood out during this run?", 1000);
            comment.SetValueWithoutNotify(_draft);
            comment.RegisterValueChangedCallback(e => _draft = e.newValue);
            content.Add(comment);
            var status = SheetUI.Body("", 15, Palette.Muted);
            Button queue = null;
            queue = SheetUI.Button("Queue Comment", () =>
            {
                _generation = game.Session.SubmitPlaytestComment(comment.value);
                if (!_generation.HasValue)
                    SheetUI.SetBodyText(status, "Comment could not be queued. Check your text or export the local record.");
                else CheckWrite();
            });
            void CheckWrite()
            {
                if (!(_generation is long generation)) return;
                bool saved = generation >= 0 && game.Storage.SavedGeneration >= generation;
                bool failed = !saved && (generation < 0 || game.Blocked);
                queue.SetEnabled(saved && game.Lab.CanComment());
                comment.isReadOnly = !saved && !failed;
                if (saved)
                {
                    _generation = null;
                    comment.value = "";
                    SheetUI.SetBodyText(status, "Comment saved locally for delivery.");
                }
                else if (failed)
                    SheetUI.SetBodyText(status, "Comment queued in memory only. Export the local record before closing.");
                else
                {
                    SheetUI.SetBodyText(status, "Saving comment. Keep this window open.");
                    status.schedule.Execute(CheckWrite).StartingIn(200);
                }
            }
            content.Add(queue);
            CheckWrite();
            content.Add(status);
        }
    }
}
