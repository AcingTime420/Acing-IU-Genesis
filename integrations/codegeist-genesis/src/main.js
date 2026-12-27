import { view, requestJira, router } from '@forge/bridge';
import { readContext, createRequestGate } from './context.js';
import './style.css';

const root = document.getElementById('app');
const requestGate = createRequestGate();

function el(tag, value, className) {
  const node = document.createElement(tag);
  if (value !== undefined) {
    node.textContent = value;
  }
  if (className) {
    node.className = className;
  }
  return node;
}

function draw(data) {
  root.replaceChildren();

  const header = el('header');
  header.append(
    el('p', 'GENESIS · CONTEXT GATE', 'eyebrow'),
    el('h1', data.key + ' · ' + data.summary),
    el('p', 'Jira status: ' + data.status, 'muted')
  );
  root.append(header);

  const status = el('section', undefined, 'status ' + (data.reviewRequired ? 'attention' : 'observed'));
  status.append(
    el('h2', data.reviewRequired ? 'Review needed' : 'Context recorded'),
    el('p', 'This is an evidence checklist, not approval or permission to ship. Human review remains mandatory.')
  );
  root.append(status);

  const list = el('section');
  list.append(el('h2', 'Decision evidence'));
  for (const check of data.checks) {
    const item = el('article', undefined, 'check');
    item.append(
      el('span', check.state.toUpperCase(), 'pill ' + check.state),
      el('h3', check.label),
      el('p', check.detail)
    );
    list.append(item);
  }
  root.append(list);

  const docs = el('section');
  docs.append(el('h2', 'Linked resources'));
  if (!data.docs.length) {
    docs.append(el('p', 'No accessible link metadata to display.', 'muted'));
  }

  for (const doc of data.docs) {
    const button = el('button', doc.title + ' ↗', 'link');
    button.addEventListener('click', () => {
      router.open(doc.url).catch(() => {
        button.textContent = 'Could not open link';
      });
    });
    docs.append(button);
  }
  root.append(docs);

  const confirmation = el('section', undefined, 'review');
  confirmation.append(
    el('h2', 'Human review'),
    el('p', 'Check each source, assess unresolved risks, and obtain approval through your existing change-control process.')
  );

  const label = el('label');
  const input = document.createElement('input');
  input.type = 'checkbox';
  label.append(input, document.createTextNode(' I have reviewed the displayed context'));
  confirmation.append(label);

  const feedback = el('p', 'No approval recorded.', 'muted');
  input.addEventListener('change', () => {
    if (input.checked) {
      feedback.textContent = 'Review acknowledged for this view only. No authorization, persistence, or Jira change.';
    } else {
      feedback.textContent = 'No approval recorded.';
    }
  });
  confirmation.append(feedback);
  root.append(confirmation);

  const retry = el('button', 'Refresh issue context', 'secondary');
  retry.addEventListener('click', load);
  root.append(retry);
}

async function load() {
  const generation = requestGate.next();
  root.replaceChildren(el('p', 'Loading issue context…'));

  try {
    const context = await view.getContext();
    if (!requestGate.isCurrent(generation)) {
      return;
    }

    const data = await readContext(requestJira, context.extension?.issue?.id);
    if (!requestGate.isCurrent(generation)) {
      return;
    }

    draw(data);
  } catch {
    if (!requestGate.isCurrent(generation)) {
      return;
    }

    root.replaceChildren(
      el('h1', 'Context unavailable'),
      el('p', 'The issue could not be read with your current permissions or the Jira service is unavailable. No decision can be made from missing context.')
    );
    const retry = el('button', 'Retry', 'secondary');
    retry.addEventListener('click', load);
    root.append(retry);
  }
}

await load();
