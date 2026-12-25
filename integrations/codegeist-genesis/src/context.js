export const validIssueId = id => typeof id === 'string' && /^\d{1,20}$/.test(id);

// Prevent an older asynchronous refresh from replacing a newer issue context.
export function createRequestGate() {
  let generation = 0;
  return {
    next: () => ++generation,
    isCurrent: requestGeneration => requestGeneration === generation
  };
}

const done = fields => fields?.status?.statusCategory?.key === 'done';

function textInADF(node, depth = 0) {
  if (depth > 30 || !node || typeof node !== 'object') {
    return false;
  }

  if (typeof node.text === 'string' && node.text.trim()) {
    return true;
  }

  if (!Array.isArray(node.content)) {
    return false;
  }

  return node.content.some(child => textInADF(child, depth + 1));
}

export function safeLink(raw) {
  try {
    const url = new URL(raw);
    if (url.protocol !== 'https:' || url.username || url.password) {
      return null;
    }
    return url.href;
  } catch {
    return null;
  }
}

const NON_BLOCKING_LINK_LABELS = new Set([
  'blocks',
  'relates to',
  'duplicates',
  'is duplicated by',
  'clones',
  'is cloned by',
  'causes',
  'is caused by',
  'is parent of',
  'is child of',
  'is required by',
  'requires'
]);

function getUnresolvedBlockers(links) {
  const blockers = [];
  let hasUnknownRelationship = false;

  for (const link of links || []) {
    const inwardIssue = link.inwardIssue;
    const outwardIssue = link.outwardIssue;
    const relatedIssue = inwardIssue || outwardIssue;
    const relationship = inwardIssue
      ? link.type?.outward
      : link.type?.inward;

    if (!relatedIssue || typeof relationship !== 'string' || !relationship.trim()) {
      hasUnknownRelationship = true;
      continue;
    }

    const normalizedRelationship = relationship.trim().toLowerCase();
    if (/^(is blocked by|blocked by)$/.test(normalizedRelationship)) {
      if (!done(relatedIssue.fields) && relatedIssue.key) {
        blockers.push(relatedIssue.key);
      }
      continue;
    }

    if (!NON_BLOCKING_LINK_LABELS.has(normalizedRelationship)) {
      hasUnknownRelationship = true;
    }
  }

  return { blockers, hasUnknownRelationship };
}

function getOpenChildKeys(children) {
  const openChildren = [];

  for (const child of children || []) {
    if (!done(child.fields) && child.key) {
      openChildren.push(child.key);
    }
  }

  return openChildren;
}

function getSafeDocuments(remoteLinks) {
  const documents = [];

  for (const link of remoteLinks || []) {
    const url = safeLink(link.object?.url);
    if (url) {
      documents.push({
        title: link.object?.title || 'Linked resource',
        url
      });
    }
  }

  return documents;
}

function descriptionCheck(description) {
  const present = textInADF(description);
  if (present) {
    return { label: 'Issue description', state: 'observed', detail: 'Description present' };
  }
  return {
    label: 'Issue description',
    state: 'review',
    detail: 'Add or review scope and acceptance criteria'
  };
}

function assigneeCheck(assignee) {
  if (assignee) {
    return { label: 'Accountable assignee', state: 'observed', detail: 'Assignee exists' };
  }
  return {
    label: 'Accountable assignee',
    state: 'review',
    detail: 'Identify a responsible owner'
  };
}

function blockerCheck(links, blockerAssessment) {
  if (links === null) {
    return {
      label: 'Blocking relationships',
      state: 'unknown',
      detail: 'Link field unavailable'
    };
  }
  if (blockerAssessment.blockers.length > 0) {
    const detail = blockerAssessment.blockers.join(', ');
    return {
      label: 'Blocking relationships',
      state: 'review',
      detail: blockerAssessment.hasUnknownRelationship
        ? detail + '; additional link types require manual review'
        : detail
    };
  }
  if (blockerAssessment.hasUnknownRelationship) {
    return {
      label: 'Blocking relationships',
      state: 'unknown',
      detail: 'Unrecognized issue-link relationship; inspect manually before treating blockers as clear'
    };
  }
  return {
    label: 'Blocking relationships',
    state: 'observed',
    detail: 'No unresolved blockers identified by recognized link labels'
  };
}

function subtaskCheck(children, openChildren) {
  if (children === null) {
    return { label: 'Subtasks', state: 'unknown', detail: 'Subtask field unavailable' };
  }
  if (openChildren.length > 0) {
    return { label: 'Subtasks', state: 'review', detail: openChildren.join(', ') };
  }
  return { label: 'Subtasks', state: 'observed', detail: 'No unresolved subtasks visible' };
}

function linkedResourceCheck(remoteLinks, documents) {
  if (remoteLinks === null) {
    return {
      label: 'Linked resources',
      state: 'unknown',
      detail: 'Remote links unavailable'
    };
  }
  if (documents.length > 0) {
    return {
      label: 'Linked resources',
      state: 'observed',
      detail: documents.length + ' HTTPS resource link(s) visible; contents not verified'
    };
  }
  return {
    label: 'Linked resources',
    state: 'review',
    detail: 'Link relevant decisions or evidence'
  };
}

export function assess(issue, remoteLinks = null) {
  if (!issue?.fields || !issue.key) {
    throw new Error('Issue unavailable');
  }

  const fields = issue.fields;
  const links = Array.isArray(fields.issuelinks) ? fields.issuelinks : null;
  const children = Array.isArray(fields.subtasks) ? fields.subtasks : null;
  const blockerAssessment = getUnresolvedBlockers(links);
  const openChildren = getOpenChildKeys(children);
  const documents = getSafeDocuments(remoteLinks);

  const checks = [
    descriptionCheck(fields.description),
    assigneeCheck(fields.assignee),
    blockerCheck(links, blockerAssessment),
    subtaskCheck(children, openChildren),
    linkedResourceCheck(remoteLinks, documents)
  ];

  return {
    key: issue.key,
    summary: fields.summary || 'Untitled',
    status: fields.status?.name || 'Unknown',
    checks,
    docs: documents,
    reviewRequired: checks.some(check => check.state !== 'observed')
  };
}

export async function readContext(requestJira, id) {
  if (!validIssueId(id)) {
    throw new Error('Invalid issue context');
  }

  const result = await requestJira(
    '/rest/api/3/issue/' + id + '?fields=summary,status,description,assignee,issuelinks,subtasks'
  );

  if (!result.ok) {
    throw new Error('Issue could not be read (' + result.status + ')');
  }

  const issue = await result.json();
  let links = null;

  try {
    const response = await requestJira('/rest/api/3/issue/' + id + '/remotelink');
    if (response.ok) {
      const payload = await response.json();
      if (Array.isArray(payload)) {
        links = payload;
      }
    }
  } catch {
    // Unknown is not success.
  }

  return assess(issue, links);
}
