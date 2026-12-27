using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using Scholarr.Api.V1.Author;
using Scholarr.Core.Books;
using Scholarr.Test.Common;

namespace Scholarr.Api.Test.Researchers
{
    [TestFixture]
    public class ResearcherEditorControllerFixture : TestBase<AuthorEditorController>
    {
        [TestCase(true)]
        [TestCase(false)]
        public void deleting_several_researchers_should_follow_the_delete_folders_box(bool deleteFiles)
        {
            Subject.DeleteAuthor(new AuthorEditorResource { AuthorIds = new List<int> { 3, 4 }, DeleteFiles = deleteFiles });

            Mocker.GetMock<IResearcherService>().Verify(s => s.DeleteResearcher(3, deleteFiles, false), Times.Once());
            Mocker.GetMock<IResearcherService>().Verify(s => s.DeleteResearcher(4, deleteFiles, false), Times.Once());
            Mocker.GetMock<IResearcherService>().VerifyNoOtherCalls();
        }
    }
}
