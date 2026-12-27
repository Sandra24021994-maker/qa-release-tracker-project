USE qa_release_tracker;

INSERT INTO projects (id, name, code, created_at) VALUES
  (1, 'Campus Portal', 'PORTAL', '2026-11-01 09:00:00.000000'),
  (2, 'Payments API', 'PAY', '2026-11-10 11:30:00.000000');

INSERT INTO releases (id, project_id, version, target_env, status, release_date) VALUES
  (1, 1, '1.4.0', 'Staging', 'InTesting', '2026-12-20'),
  (2, 1, '1.5.0', 'Production', 'Draft', '2027-01-15'),
  (3, 2, '2.1.0', 'Production', 'Blocked', '2026-12-18');

-- Release 1: one suite is flaky (first run failed, second run passed).
INSERT INTO test_runs (release_id, suite_name, total_tests, passed, failed, skipped, duration_ms, executed_at) VALUES
  (1, 'Smoke', 40, 38, 2, 0, 12500, '2026-12-18 10:00:00.000000'),
  (1, 'Smoke', 40, 40, 0, 0, 11800, '2026-12-19 16:20:00.000000'),
  (1, 'Regression', 120, 118, 0, 2, 84500, '2026-12-19 17:05:00.000000');

-- Release 2: no tests yet.
-- Release 3: failures and a blocker.
INSERT INTO test_runs (release_id, suite_name, total_tests, passed, failed, skipped, duration_ms, executed_at) VALUES
  (3, 'Payments', 80, 70, 10, 0, 40200, '2026-12-17 14:00:00.000000');

INSERT INTO defects (release_id, title, severity, status, is_blocker, external_key) VALUES
  (1, 'Intermittent timeout on the login page', 'Medium', 'Resolved', 0, 'PORTAL-214'),
  (1, 'Incorrect date format in the report', 'Low', 'Open', 0, 'PORTAL-221'),
  (3, 'Duplicate refund posting', 'Critical', 'Open', 1, 'PAY-88'),
  (3, 'Slow /health endpoint response', 'High', 'InProgress', 0, 'PAY-91');
