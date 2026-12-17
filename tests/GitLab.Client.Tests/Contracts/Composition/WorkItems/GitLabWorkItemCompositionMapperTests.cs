namespace GitLab.Client.Tests.Contracts.Composition.WorkItems;

public sealed class GitLabWorkItemCompositionMapperTests
{
    [Fact]
    public void Map_CompletePlan_PreservesRouteInstancesOpaqueIdsAndNormalizedWidgets()
    {
        GitLabWorkItemLocator locator = new("group/platform", 7);
        GitLabProject project = new() { Id = 42, PathWithNamespace = locator.NamespacePath };
        GitLabIssue issue = CreateIssue(locator.Iid, project.Id);
        GitLabEpic epic = new() { Id = 700, WorkItemId = 701, Iid = locator.Iid };
        IReadOnlyList<GitLabWorkItemUser> assignees = [CreateUser("gid://gitlab/User/47")];
        GitLabGraphQlGlobalId graphQlId = new("gid://gitlab/WorkItem/opaque-7");
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            graphQlId,
            locator.Iid.ToString(CultureInfo.InvariantCulture),
            [
                new GitLabWorkItemDescriptionWidget
                {
                    Description = "GraphQL description", DescriptionHtml = "<p>GraphQL description</p>"
                },
                new GitLabWorkItemAssigneesWidget
                {
                    Assignees = new GitLabWorkItemUserConnection { Nodes = assignees }
                },
                new GitLabWorkItemHealthStatusWidget { HealthStatus = GitLabWorkItemHealthStatus.NeedsAttention },
                new GitLabWorkItemStartAndDueDateWidget
                {
                    StartDate = new DateOnly(2026, 1, 2), DueDate = new DateOnly(2026, 1, 3), IsFixed = true
                },
                new GitLabWorkItemColorWidget { Color = "#123456", TextColor = "#ffffff" }
            ]);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput
            {
                Locator = locator,
                RestProject = project,
                RestIssue = issue,
                LegacyRestEpic = epic,
                GraphQlWorkItem = graphQlWorkItem
            },
            GitLabWorkItemCompositionLoadPlan.Complete);

        Assert.Same(locator, composition.Locator);
        Assert.Same(project, composition.RestProject);
        Assert.Same(issue, composition.RestIssue);
        Assert.Same(epic, composition.LegacyRestEpic);
        Assert.Same(graphQlWorkItem, composition.GraphQlWorkItem);
        GitLabWorkItem composedWorkItem = Assert.IsType<GitLabWorkItem>(composition.GraphQlWorkItem);
        GitLabGraphQlGlobalId composedWorkItemId = Assert.IsType<GitLabGraphQlGlobalId>(composedWorkItem.Id);
        Assert.Same(graphQlId, composedWorkItemId);
        Assert.Equal("gid://gitlab/WorkItem/opaque-7", composedWorkItemId.Value);
        Assert.NotEqual(epic.Id!.Value.ToString(CultureInfo.InvariantCulture),
            composedWorkItemId.Value);

        Assert.True(composition.GraphQlWidgets.HasDescriptionWidget);
        Assert.Equal("GraphQL description", composition.GraphQlWidgets.Description);
        Assert.Equal("<p>GraphQL description</p>", composition.GraphQlWidgets.DescriptionHtml);
        Assert.True(composition.GraphQlWidgets.HasAssigneesWidget);
        Assert.Same(assignees, composition.GraphQlWidgets.Assignees);
        Assert.True(composition.GraphQlWidgets.HasHealthStatusWidget);
        Assert.Equal(GitLabWorkItemHealthStatus.NeedsAttention, composition.GraphQlWidgets.HealthStatus);
        Assert.True(composition.GraphQlWidgets.HasStartAndDueDateWidget);
        Assert.Equal(new DateOnly(2026, 1, 2), composition.GraphQlWidgets.StartDate);
        Assert.Equal(new DateOnly(2026, 1, 3), composition.GraphQlWidgets.DueDate);
        Assert.True(composition.GraphQlWidgets.DatesAreFixed);
        Assert.True(composition.GraphQlWidgets.HasColorWidget);
        Assert.Equal("#123456", composition.GraphQlWidgets.Color);
        Assert.Equal("#ffffff", composition.GraphQlWidgets.TextColor);

        Assert.True(composition.Sources.RestProject.IsLoaded);
        Assert.True(composition.Sources.RestIssue.IsLoaded);
        Assert.True(composition.Sources.LegacyRestEpic.IsLoaded);
        Assert.True(composition.Sources.GraphQlCore.IsLoaded);
        Assert.True(composition.Sources.GraphQlDescriptionWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlAssigneesWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlHealthStatusWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlStartAndDueDateWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlColorWidget.IsLoaded);

        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.LocatorNamespaceToRestProjectPath);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.LocatorIidToRestIssueIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.LocatorIidToLegacyRestEpicIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.LocatorIidToGraphQlWorkItemIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.RestIssueProjectIdToRestProjectId);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.RestIssueIidToGraphQlWorkItemIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.LegacyRestEpicIidToGraphQlWorkItemIid);
    }

    [Fact]
    public void Map_GraphQLOnlyPlan_PreservesRequestedUnavailableResultWithoutSynthesizingRestDtos()
    {
        GitLabWorkItemLocator locator = new("group/platform", 8);
        GitLabProject project = new() { Id = 42, PathWithNamespace = locator.NamespacePath };
        GitLabIssue issue = CreateIssue(locator.Iid, project.Id);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { Locator = locator, RestProject = project, RestIssue = issue },
            GitLabWorkItemCompositionLoadPlan.GraphQlCore);

        Assert.Null(composition.RestProject);
        Assert.Null(composition.RestIssue);
        Assert.Null(composition.LegacyRestEpic);
        Assert.Null(composition.GraphQlWorkItem);
        Assert.True(composition.Sources.GraphQlCore.WasRequested);
        Assert.False(composition.Sources.GraphQlCore.IsAvailable);
        Assert.False(composition.Sources.GraphQlCore.IsLoaded);
        Assert.False(composition.Sources.RestProject.WasRequested);
        Assert.True(composition.Sources.RestProject.IsAvailable);
        Assert.False(composition.Sources.RestProject.IsLoaded);
        Assert.False(composition.Sources.RestIssue.WasRequested);
        Assert.True(composition.Sources.RestIssue.IsAvailable);
        Assert.False(composition.Sources.RestIssue.IsLoaded);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Unavailable,
            composition.Correlation.LocatorIidToGraphQlWorkItemIid);
    }

    [Fact]
    public void Constructor_WidgetSelection_NormalizesGraphQLCoreDependency()
    {
        GitLabWorkItemCompositionLoadPlan plan = new(GitLabWorkItemCompositionSection.GraphQlDescriptionWidget);

        Assert.Equal(
            GitLabWorkItemCompositionSection.GraphQlCore |
            GitLabWorkItemCompositionSection.GraphQlDescriptionWidget,
            plan.Sections);
        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlCore));
        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlDescriptionWidget));
        Assert.False(plan.Includes(GitLabWorkItemCompositionSection.GraphQlAssigneesWidget));
    }

    [Fact]
    public void Map_RequestedWidgetAbsentFromGraphQLProjection_TracksPartialAvailabilityWithoutInventingValues()
    {
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/no-description"),
            "9",
            []);
        GitLabWorkItemCompositionLoadPlan plan = new(GitLabWorkItemCompositionSection.GraphQlDescriptionWidget);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { GraphQlWorkItem = graphQlWorkItem },
            plan);

        Assert.True(composition.Sources.GraphQlCore.IsLoaded);
        Assert.True(composition.Sources.GraphQlDescriptionWidget.WasRequested);
        Assert.False(composition.Sources.GraphQlDescriptionWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlDescriptionWidget.IsLoaded);
        Assert.False(composition.GraphQlWidgets.HasDescriptionWidget);
        Assert.Null(composition.GraphQlWidgets.Description);
        Assert.Null(composition.GraphQlWidgets.DescriptionHtml);
    }

    [Fact]
    public void Map_UnrequestedAvailableWidget_DoesNotLeakTheProjectionIntoNormalizedOutput()
    {
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/description-not-requested"),
            "10",
            [new GitLabWorkItemDescriptionWidget { Description = "must remain unselected" }]);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { GraphQlWorkItem = graphQlWorkItem },
            GitLabWorkItemCompositionLoadPlan.GraphQlCore);

        Assert.Same(graphQlWorkItem, composition.GraphQlWorkItem);
        Assert.False(composition.Sources.GraphQlDescriptionWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlDescriptionWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlDescriptionWidget.IsLoaded);
        Assert.False(composition.GraphQlWidgets.HasDescriptionWidget);
        Assert.Null(composition.GraphQlWidgets.Description);
    }

    [Fact]
    public void Map_EmptyAssigneeNodes_RemainsDistinctFromAnUnavailableWidget()
    {
        IReadOnlyList<GitLabWorkItemUser> assignees = [];
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/no-assignees"),
            "11",
            [
                new GitLabWorkItemAssigneesWidget { Assignees = new GitLabWorkItemUserConnection { Nodes = assignees } }
            ]);
        GitLabWorkItemCompositionLoadPlan plan = new(GitLabWorkItemCompositionSection.GraphQlAssigneesWidget);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { GraphQlWorkItem = graphQlWorkItem },
            plan);

        Assert.True(composition.Sources.GraphQlAssigneesWidget.IsLoaded);
        Assert.True(composition.GraphQlWidgets.HasAssigneesWidget);
        Assert.NotNull(composition.GraphQlWidgets.Assignees);
        Assert.Same(assignees, composition.GraphQlWidgets.Assignees);
        Assert.Empty(composition.GraphQlWidgets.Assignees);
    }

    [Fact]
    public void Map_MismatchedComparableSources_ReportsEveryMismatchWithoutDiscardingRouteDtos()
    {
        GitLabWorkItemLocator locator = new("group/platform", 12);
        GitLabProject project = new() { Id = 42, PathWithNamespace = "other/namespace" };
        GitLabIssue issue = CreateIssue(13, 43);
        GitLabEpic epic = new() { Iid = 14 };
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/different"),
            "15",
            []);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput
            {
                Locator = locator,
                RestProject = project,
                RestIssue = issue,
                LegacyRestEpic = epic,
                GraphQlWorkItem = graphQlWorkItem
            },
            GitLabWorkItemCompositionLoadPlan.Complete);

        Assert.Same(project, composition.RestProject);
        Assert.Same(issue, composition.RestIssue);
        Assert.Same(epic, composition.LegacyRestEpic);
        Assert.Same(graphQlWorkItem, composition.GraphQlWorkItem);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.LocatorNamespaceToRestProjectPath);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.LocatorIidToRestIssueIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.LocatorIidToLegacyRestEpicIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.LocatorIidToGraphQlWorkItemIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.RestIssueProjectIdToRestProjectId);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.RestIssueIidToGraphQlWorkItemIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Mismatch,
            composition.Correlation.LegacyRestEpicIidToGraphQlWorkItemIid);
    }

    [Fact]
    public void Map_InvalidGraphQLIid_ReportsInvalidWithoutParsingOrReplacingItsOpaqueGlobalId()
    {
        GitLabGraphQlGlobalId opaqueId = new("gid://gitlab/Issue/legacy-compatible-value");
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(opaqueId, "not-a-positive-integer", []);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput
            {
                Locator = new GitLabWorkItemLocator("group/platform", 16), GraphQlWorkItem = graphQlWorkItem
            },
            GitLabWorkItemCompositionLoadPlan.GraphQlCore);

        GitLabWorkItem composedWorkItem = Assert.IsType<GitLabWorkItem>(composition.GraphQlWorkItem);
        GitLabGraphQlGlobalId composedWorkItemId = Assert.IsType<GitLabGraphQlGlobalId>(composedWorkItem.Id);
        Assert.Same(opaqueId, composedWorkItemId);
        Assert.Equal("gid://gitlab/Issue/legacy-compatible-value", composedWorkItemId.Value);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Invalid,
            composition.Correlation.LocatorIidToGraphQlWorkItemIid);
    }

    [Fact]
    public void Map_LegacyEpicNumericIds_AreNotInferredFromGraphQLGlobalId()
    {
        GitLabEpic epic = new() { Id = 900, WorkItemId = 901, Iid = 17 };
        GitLabGraphQlGlobalId opaqueId = new("gid://gitlab/WorkItem/902");
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(opaqueId, "17", []);
        GitLabWorkItemCompositionLoadPlan plan = new(
            GitLabWorkItemCompositionSection.LegacyRestEpic |
            GitLabWorkItemCompositionSection.GraphQlCore);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { LegacyRestEpic = epic, GraphQlWorkItem = graphQlWorkItem },
            plan);

        Assert.Same(epic, composition.LegacyRestEpic);
        Assert.Same(graphQlWorkItem, composition.GraphQlWorkItem);
        GitLabWorkItem composedWorkItem = Assert.IsType<GitLabWorkItem>(composition.GraphQlWorkItem);
        Assert.Equal("gid://gitlab/WorkItem/902", Assert.IsType<GitLabGraphQlGlobalId>(composedWorkItem.Id).Value);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Matches,
            composition.Correlation.LegacyRestEpicIidToGraphQlWorkItemIid);
        Assert.Equal(GitLabWorkItemCompositionCorrelationStatus.Unavailable,
            composition.Correlation.LocatorIidToLegacyRestEpicIid);
    }

    [Fact]
    public void Constructor_AdditionalWidgetSelection_NormalizesGraphQLCoreDependency()
    {
        GitLabWorkItemCompositionLoadPlan plan = new(
            GitLabWorkItemCompositionSection.GraphQlLabelsWidget |
            GitLabWorkItemCompositionSection.GraphQlMilestoneWidget |
            GitLabWorkItemCompositionSection.GraphQlIterationWidget |
            GitLabWorkItemCompositionSection.GraphQlHierarchyWidget);

        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlCore));
        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlLabelsWidget));
        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlMilestoneWidget));
        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlIterationWidget));
        Assert.True(plan.Includes(GitLabWorkItemCompositionSection.GraphQlHierarchyWidget));
        Assert.False(plan.Includes(GitLabWorkItemCompositionSection.GraphQlDescriptionWidget));
        Assert.True(GitLabWorkItemCompositionLoadPlan.CuratedGraphQl.Includes(
            GitLabWorkItemCompositionSection.GraphQlLabelsWidget |
            GitLabWorkItemCompositionSection.GraphQlMilestoneWidget |
            GitLabWorkItemCompositionSection.GraphQlIterationWidget |
            GitLabWorkItemCompositionSection.GraphQlHierarchyWidget));
        Assert.True(GitLabWorkItemCompositionLoadPlan.Complete.Includes(
            GitLabWorkItemCompositionSection.GraphQlLabelsWidget |
            GitLabWorkItemCompositionSection.GraphQlMilestoneWidget |
            GitLabWorkItemCompositionSection.GraphQlIterationWidget |
            GitLabWorkItemCompositionSection.GraphQlHierarchyWidget));
    }

    [Fact]
    public void Map_AdditionalWidgets_PreservesDirectGraphQLReferencesWithoutRestNumericIdJoins()
    {
        GitLabGraphQlGlobalId labelId = new("gid://gitlab/Label/opaque-300");
        GitLabGraphQlGlobalId milestoneId = new("gid://gitlab/Milestone/opaque-400");
        GitLabGraphQlGlobalId iterationId = new("gid://gitlab/Iteration/opaque-500");
        GitLabGraphQlGlobalId parentId = new("gid://gitlab/WorkItem/opaque-parent");
        GitLabGraphQlGlobalId childId = new("gid://gitlab/WorkItem/opaque-child");
        GitLabGraphQlGlobalId ancestorId = new("gid://gitlab/WorkItem/opaque-ancestor");
        GitLabWorkItemLabel label = new() { Id = labelId, Title = "GraphQL-only label" };
        GitLabWorkItemLabelConnection labels = new()
        {
            Nodes = [label],
            PageInfo = new GitLabWorkItemPageInfo { HasNextPage = true, EndCursor = "labels-cursor" }
        };
        GitLabWorkItemMilestone milestone = new() { Id = milestoneId, Title = "GraphQL milestone" };
        GitLabWorkItemIteration iteration = new() { Id = iterationId, Title = "GraphQL iteration" };
        GitLabWorkItemReference parent = new() { Id = parentId, Iid = "21", Title = "Parent" };
        GitLabWorkItemReference child = new() { Id = childId, Iid = "22", Title = "Child" };
        GitLabWorkItemReference ancestor = new() { Id = ancestorId, Iid = "20", Title = "Ancestor" };
        GitLabWorkItemReferenceConnection children = new()
        {
            Nodes = [child],
            PageInfo = new GitLabWorkItemPageInfo { HasNextPage = true, EndCursor = "children-cursor" }
        };
        GitLabWorkItemReferenceConnection ancestors = new()
        {
            Nodes = [ancestor],
            PageInfo = new GitLabWorkItemPageInfo { HasPreviousPage = true, StartCursor = "ancestors-cursor" }
        };
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/opaque-root"),
            "23",
            [
                new GitLabWorkItemLabelsWidget { Labels = labels },
                new GitLabWorkItemMilestoneWidget { Milestone = milestone },
                new GitLabWorkItemIterationWidget { Iteration = iteration },
                new GitLabWorkItemHierarchyWidget
                {
                    Parent = parent,
                    Children = children,
                    Ancestors = ancestors,
                    HasChildren = true,
                    HasParent = true
                }
            ]);
        GitLabEpic legacyEpic = new() { Id = 300, WorkItemId = 400, Iid = 23 };
        GitLabLabel restLabel = new() { Id = 300, Name = "REST label" };
        GitLabMilestone restMilestone = new()
        {
            Id = 400,
            Iid = 4,
            Title = "REST milestone",
            State = "active",
            WebUrl = new Uri("https://gitlab.example/groups/group/-/milestones/4")
        };
        GitLabIteration restIteration = new() { Id = 500 };
        GitLabWorkItemCompositionLoadPlan plan = new(
            GitLabWorkItemCompositionSection.LegacyRestEpic |
            GitLabWorkItemCompositionSection.GraphQlLabelsWidget |
            GitLabWorkItemCompositionSection.GraphQlMilestoneWidget |
            GitLabWorkItemCompositionSection.GraphQlIterationWidget |
            GitLabWorkItemCompositionSection.GraphQlHierarchyWidget);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { LegacyRestEpic = legacyEpic, GraphQlWorkItem = graphQlWorkItem },
            plan);

        Assert.True(composition.Sources.GraphQlLabelsWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlMilestoneWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlIterationWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlHierarchyWidget.IsLoaded);
        Assert.True(composition.GraphQlWidgets.HasLabelsWidget);
        Assert.Same(labels, composition.GraphQlWidgets.Labels);
        GitLabWorkItemLabel composedLabel =
            Assert.IsType<GitLabWorkItemLabel>(Assert.Single(composition.GraphQlWidgets.Labels!.Nodes!));
        GitLabGraphQlGlobalId composedLabelId = Assert.IsType<GitLabGraphQlGlobalId>(composedLabel.Id);
        Assert.Same(labelId, composedLabelId);
        Assert.True(composition.GraphQlWidgets.HasMilestoneWidget);
        Assert.Same(milestone, composition.GraphQlWidgets.Milestone);
        Assert.Same(milestoneId, composition.GraphQlWidgets.Milestone!.Id);
        Assert.True(composition.GraphQlWidgets.HasIterationWidget);
        Assert.Same(iteration, composition.GraphQlWidgets.Iteration);
        Assert.Same(iterationId, composition.GraphQlWidgets.Iteration!.Id);
        Assert.True(composition.GraphQlWidgets.HasHierarchyWidget);
        Assert.Same(parent, composition.GraphQlWidgets.Parent);
        Assert.Same(children, composition.GraphQlWidgets.Children);
        Assert.Same(ancestors, composition.GraphQlWidgets.Ancestors);
        Assert.True(composition.GraphQlWidgets.HasChildren);
        Assert.True(composition.GraphQlWidgets.HasParent);
        Assert.IsType<GitLabWorkItemReference>(composition.GraphQlWidgets.Parent);
        Assert.IsType<GitLabWorkItemReference>(Assert.Single(composition.GraphQlWidgets.Children!.Nodes!));
        Assert.NotEqual(restLabel.Id.ToString(CultureInfo.InvariantCulture), labelId.Value);
        Assert.NotEqual(restMilestone.Id.ToString(CultureInfo.InvariantCulture), milestoneId.Value);
        Assert.NotEqual(restIteration.Id.ToString(CultureInfo.InvariantCulture), iterationId.Value);
        Assert.NotEqual(legacyEpic.Id!.Value.ToString(CultureInfo.InvariantCulture), parentId.Value);
    }

    [Fact]
    public void Map_AdditionalWidgetNullValuesAndEmptyLabels_RemainDistinctFromAbsentWidgets()
    {
        IReadOnlyList<GitLabWorkItemLabel?> emptyLabels = [];
        GitLabWorkItemLabelConnection labels = new() { Nodes = emptyLabels };
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/partial-additional-widgets"),
            "24",
            [
                new GitLabWorkItemLabelsWidget { Labels = labels },
                new GitLabWorkItemMilestoneWidget(),
                new GitLabWorkItemIterationWidget(),
                new GitLabWorkItemHierarchyWidget()
            ]);
        GitLabWorkItemCompositionLoadPlan plan = new(
            GitLabWorkItemCompositionSection.GraphQlLabelsWidget |
            GitLabWorkItemCompositionSection.GraphQlMilestoneWidget |
            GitLabWorkItemCompositionSection.GraphQlIterationWidget |
            GitLabWorkItemCompositionSection.GraphQlHierarchyWidget);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { GraphQlWorkItem = graphQlWorkItem },
            plan);

        Assert.True(composition.Sources.GraphQlLabelsWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlMilestoneWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlIterationWidget.IsLoaded);
        Assert.True(composition.Sources.GraphQlHierarchyWidget.IsLoaded);
        Assert.True(composition.GraphQlWidgets.HasLabelsWidget);
        Assert.Same(labels, composition.GraphQlWidgets.Labels);
        Assert.Same(emptyLabels, composition.GraphQlWidgets.Labels!.Nodes);
        Assert.Empty(composition.GraphQlWidgets.Labels.Nodes!);
        Assert.True(composition.GraphQlWidgets.HasMilestoneWidget);
        Assert.Null(composition.GraphQlWidgets.Milestone);
        Assert.True(composition.GraphQlWidgets.HasIterationWidget);
        Assert.Null(composition.GraphQlWidgets.Iteration);
        Assert.True(composition.GraphQlWidgets.HasHierarchyWidget);
        Assert.Null(composition.GraphQlWidgets.Parent);
        Assert.Null(composition.GraphQlWidgets.Children);
        Assert.Null(composition.GraphQlWidgets.Ancestors);
        Assert.Null(composition.GraphQlWidgets.HasChildren);
        Assert.Null(composition.GraphQlWidgets.HasParent);
    }

    [Fact]
    public void Map_RequestedAdditionalWidgetsAbsent_TracksAvailabilityWithoutInventingValues()
    {
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/absent-additional-widgets"),
            "25",
            []);
        GitLabWorkItemCompositionLoadPlan plan = new(
            GitLabWorkItemCompositionSection.GraphQlLabelsWidget |
            GitLabWorkItemCompositionSection.GraphQlMilestoneWidget |
            GitLabWorkItemCompositionSection.GraphQlIterationWidget |
            GitLabWorkItemCompositionSection.GraphQlHierarchyWidget);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { GraphQlWorkItem = graphQlWorkItem },
            plan);

        Assert.True(composition.Sources.GraphQlCore.IsLoaded);
        Assert.True(composition.Sources.GraphQlLabelsWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlMilestoneWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlIterationWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlHierarchyWidget.WasRequested);
        Assert.False(composition.Sources.GraphQlLabelsWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlMilestoneWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlIterationWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlHierarchyWidget.IsAvailable);
        Assert.False(composition.GraphQlWidgets.HasLabelsWidget);
        Assert.False(composition.GraphQlWidgets.HasMilestoneWidget);
        Assert.False(composition.GraphQlWidgets.HasIterationWidget);
        Assert.False(composition.GraphQlWidgets.HasHierarchyWidget);
        Assert.Null(composition.GraphQlWidgets.Labels);
        Assert.Null(composition.GraphQlWidgets.Milestone);
        Assert.Null(composition.GraphQlWidgets.Iteration);
        Assert.Null(composition.GraphQlWidgets.Parent);
        Assert.Null(composition.GraphQlWidgets.Children);
        Assert.Null(composition.GraphQlWidgets.Ancestors);
    }

    [Fact]
    public void Map_UnrequestedAdditionalWidgets_DoNotLeakIntoNormalizedOutput()
    {
        GitLabWorkItemLabelConnection labels = new() { Nodes = [] };
        GitLabWorkItem graphQlWorkItem = CreateWorkItem(
            new GitLabGraphQlGlobalId("gid://gitlab/WorkItem/unrequested-additional-widgets"),
            "26",
            [
                new GitLabWorkItemLabelsWidget { Labels = labels },
                new GitLabWorkItemMilestoneWidget { Milestone = new GitLabWorkItemMilestone { Title = "hidden" } },
                new GitLabWorkItemIterationWidget { Iteration = new GitLabWorkItemIteration { Title = "hidden" } },
                new GitLabWorkItemHierarchyWidget { HasChildren = true, HasParent = true }
            ]);

        GitLabWorkItemComposition composition = GitLabWorkItemCompositionMapper.Map(
            new GitLabWorkItemCompositionInput { GraphQlWorkItem = graphQlWorkItem },
            GitLabWorkItemCompositionLoadPlan.GraphQlCore);

        Assert.False(composition.Sources.GraphQlLabelsWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlLabelsWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlMilestoneWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlMilestoneWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlIterationWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlIterationWidget.IsAvailable);
        Assert.False(composition.Sources.GraphQlHierarchyWidget.WasRequested);
        Assert.True(composition.Sources.GraphQlHierarchyWidget.IsAvailable);
        Assert.False(composition.GraphQlWidgets.HasLabelsWidget);
        Assert.False(composition.GraphQlWidgets.HasMilestoneWidget);
        Assert.False(composition.GraphQlWidgets.HasIterationWidget);
        Assert.False(composition.GraphQlWidgets.HasHierarchyWidget);
        Assert.Null(composition.GraphQlWidgets.Labels);
        Assert.Null(composition.GraphQlWidgets.Milestone);
        Assert.Null(composition.GraphQlWidgets.Iteration);
        Assert.Null(composition.GraphQlWidgets.Parent);
        Assert.Null(composition.GraphQlWidgets.Children);
        Assert.Null(composition.GraphQlWidgets.Ancestors);
    }

    [Fact]
    public void Map_NullInput_ThrowsWithTheInputParameterName()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(() =>
            GitLabWorkItemCompositionMapper.Map(null!, GitLabWorkItemCompositionLoadPlan.Empty));

        Assert.Equal("input", exception.ParamName);
    }

    [Fact]
    public void Constructor_UnsupportedSection_Throws()
    {
        ArgumentOutOfRangeException exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new GitLabWorkItemCompositionLoadPlan((GitLabWorkItemCompositionSection)(1 << 13)));

        Assert.Equal("sections", exception.ParamName);
    }

    private static GitLabIssue CreateIssue(long iid, long? projectId)
    {
        return new GitLabIssue
        {
            Id = 1000 + iid,
            Iid = iid,
            ProjectId = projectId,
            Title = "Work item route DTO",
            State = "opened",
            WebUrl = new Uri($"https://gitlab.example/group/platform/-/issues/{iid}")
        };
    }

    private static GitLabWorkItem CreateWorkItem(
        GitLabGraphQlGlobalId id,
        string iid,
        IReadOnlyList<GitLabWorkItemWidget> widgets)
    {
        return new GitLabWorkItem
        {
            Id = id,
            Iid = iid,
            Title = "Work item GraphQL DTO",
            State = GitLabWorkItemState.Open,
            Widgets = widgets
        };
    }

    private static GitLabWorkItemUser CreateUser(string id)
    {
        return new GitLabWorkItemUser { Id = new GitLabGraphQlGlobalId(id), Name = "Ada Lovelace", Username = "ada" };
    }
}