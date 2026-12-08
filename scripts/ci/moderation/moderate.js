// Moderates new and edited issues and comments by people outside the project (ADR 0020). Called by
// .github/workflows/moderation.yml through actions/github-script. The patterns live in rules.js.
//
// A matching comment is hidden as spam (minimizeComment), not deleted, so it stays as evidence for a report to GitHub.
// Issue bodies can't be hidden, so a matching issue is closed as not planned and locked as spam. Either way the
// repository owner is alerted in an issue that links to the item and names the rules that matched, without repeating
// the text.
"use strict";

const { RULES, WEAK_RULES_NEEDED } = require("./rules.js");

// author_association values whose posts are never checked.
const TRUSTED_ASSOCIATIONS = new Set(["OWNER", "MEMBER", "COLLABORATOR"]);

const ALERT_LABEL = "moderation";

function escapeRegExp(text) {
  return text.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

// Undoes the cheap tricks that keep a pattern from matching, and blanks links to this repository so its own release
// archives never count as a suspicious download.
function normalize(text, repository) {
  let result = (text ?? "").normalize("NFKC");
  result = result.replace(/[­​-‏⁠-⁤﻿]/g, "");
  result = result.replace(/&#(\d+);/g, (_, code) => String.fromCodePoint(Number(code)));
  result = result.replace(/&#x([0-9a-f]+);/gi, (_, code) => String.fromCodePoint(parseInt(code, 16)));
  result = result.replace(/(?<=\p{L})`(?=\p{L})/gu, "");
  if (repository) {
    const own = new RegExp(`https?://(?:www\\.)?github\\.com/${escapeRegExp(repository)}(?:[/?#]\\S*)?(?=\\s|$)`, "gim");
    result = result.replace(own, "[repository link]");
  }
  return result;
}

// Returns which rules match and whether that's enough to hide the text.
function classify(text, repository) {
  const normalized = normalize(text, repository);
  const matched = RULES.filter((rule) => rule.pattern.test(normalized));
  const strong = matched.filter((rule) => rule.strength === "strong");
  const weak = matched.filter((rule) => rule.strength === "weak");
  return {
    hide: strong.length > 0 || weak.length >= WEAK_RULES_NEEDED,
    rules: matched.map((rule) => rule.name),
  };
}

function isExempt(user, association) {
  return TRUSTED_ASSOCIATIONS.has(association) || user?.type === "Bot";
}

async function hideComment(github, comment) {
  await github.graphql(
    `mutation($id: ID!) {
      minimizeComment(input: { subjectId: $id, classifier: SPAM }) { minimizedComment { isMinimized } }
    }`,
    { id: comment.node_id },
  );
}

async function closeAndLockIssue(github, repo, issue) {
  await github.rest.issues.update({ ...repo, issue_number: issue.number, state: "closed", state_reason: "not_planned" });
  await github.rest.issues.lock({ ...repo, issue_number: issue.number, lock_reason: "spam" });
}

async function ensureAlertLabel(github, repo) {
  try {
    await github.rest.issues.createLabel({
      ...repo,
      name: ALERT_LABEL,
      color: "b60205",
      description: "Content hidden by the moderation workflow",
    });
  } catch (error) {
    if (error.status !== 422) throw error; // 422: the label exists already.
  }
}

function alertText(item) {
  const { repository, login, association, kind, url, rules, action } = item;
  return [
    `The moderation workflow ${action}. The text isn't repeated here.`,
    "",
    `- Item: ${url} (${kind})`,
    `- Author: [${login}](https://github.com/${login}), association \`${association}\``,
    `- Matched rules: ${rules.map((rule) => `\`${rule}\``).join(", ")} (scripts/ci/moderation/rules.js)`,
    "",
    "What to do:",
    "",
    `1. If it's malicious, report the account: https://github.com/contact/report-abuse?report=${login}`,
    "2. Block the account: https://github.com/settings/blocked_users",
    "3. If it's a false positive: unhide the comment (or reopen and unlock the issue), and tune the rule.",
    `4. During a wave of spam, set temporary interaction limits: https://github.com/${repository}/settings/interaction_limits`,
    "",
    "Close this issue when it's handled.",
  ].join("\n");
}

// One open alert issue per author: later hits from the same account are added as comments.
async function alertOwner(github, repo, item) {
  await ensureAlertLabel(github, repo);
  const title = `Moderation: hidden content from ${item.login}`;
  const open = await github.paginate(github.rest.issues.listForRepo, {
    ...repo,
    state: "open",
    labels: ALERT_LABEL,
    per_page: 100,
  });
  const existing = open.find((issue) => issue.title === title);
  if (existing) {
    await github.rest.issues.createComment({ ...repo, issue_number: existing.number, body: alertText(item) });
    return existing.html_url;
  }
  const created = await github.rest.issues.create({
    ...repo,
    title,
    body: alertText(item),
    labels: [ALERT_LABEL],
    assignees: [repo.owner],
  });
  return created.data.html_url;
}

async function run({ github, context, core }) {
  const repo = context.repo;
  const repository = `${repo.owner}/${repo.repo}`;
  const { comment, issue } = context.payload;
  const subject = comment ?? issue;
  if (!subject) {
    core.info("Nothing to check in this event.");
    return;
  }

  const login = subject.user?.login ?? "unknown";
  const association = subject.author_association ?? "NONE";
  if (isExempt(subject.user, association)) {
    core.info(`Skipped: ${login} is ${association}.`);
    return;
  }

  const text = comment ? comment.body : `${issue.title ?? ""}\n${issue.body ?? ""}`;
  const verdict = classify(text, repository);
  if (!verdict.hide) {
    core.info(verdict.rules.length ? `Not hidden; weak rules only: ${verdict.rules.join(", ")}.` : "Nothing matched.");
    return;
  }

  let action;
  if (comment) {
    await hideComment(github, comment);
    action = "hid a comment as spam";
  } else {
    await closeAndLockIssue(github, repo, issue);
    action = "closed and locked an issue as spam (issue text can't be hidden; delete the issue after reporting it)";
  }

  const alertUrl = await alertOwner(github, repo, {
    repository,
    login,
    association,
    kind: comment ? "comment" : "issue",
    url: subject.html_url,
    rules: verdict.rules,
    action,
  });
  core.warning(`Moderation ${action}: ${subject.html_url} by ${login} (${verdict.rules.join(", ")}). Alert: ${alertUrl}`);
}

module.exports = { run, classify, normalize, isExempt };
