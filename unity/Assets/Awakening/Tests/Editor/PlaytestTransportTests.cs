using System.Linq;
using System.Text;
using Awakening.Platform;
using NUnit.Framework;

namespace Awakening.Tests.Editor
{
    public class PlaytestTransportTests
    {
        [Test]
        public void ResponseCapCountsBytesAcrossChunksAndRejectsPartialReceipts()
        {
            using var download = new PlaytestDownload();
            string body = new string('x', 16381) + "€";
            byte[] data = Encoding.UTF8.GetBytes(body);
            Assert.That(download.Append(data, 16383), Is.True);
            Assert.That(download.Append(new[] { data[16383] }, 1), Is.True);
            Assert.That(download.Body, Is.EqualTo(body));
            Assert.That(download.Append(data, 1), Is.False);
            Assert.That(download.Oversized, Is.True);
            Assert.That(download.Body, Is.Empty);
        }

        [Test]
        public void InvalidUrlCompletesOnceOrIsCancelled()
        {
            var transport = new PlaytestTransportAdapter();
            transport.Send("batch", "https://[bad", "{}");
            var response = transport.PollResponses().Single();
            Assert.That(response.Id, Is.EqualTo("batch"));
            Assert.That(response.Status, Is.Zero);
            Assert.That(transport.PollResponses(), Is.Empty);
            transport.Send("cancel", "https://[bad", "{}");
            transport.Cancel();
            Assert.That(transport.PollResponses(), Is.Empty);
        }
    }
}
