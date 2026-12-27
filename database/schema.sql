CREATE DATABASE IF NOT EXISTS qa_release_tracker
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE qa_release_tracker;

CREATE TABLE IF NOT EXISTS users (
  id INT NOT NULL AUTO_INCREMENT,
  username VARCHAR(80) NOT NULL,
  display_name VARCHAR(150) NOT NULL,
  password_hash VARCHAR(500) NOT NULL,
  failed_login_count INT NOT NULL DEFAULT 0,
  lockout_until DATETIME(6) NULL,
  created_at DATETIME(6) NOT NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_users_username (username)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS projects (
  id INT NOT NULL AUTO_INCREMENT,
  name VARCHAR(200) NOT NULL,
  code VARCHAR(50) NOT NULL,
  created_at DATETIME(6) NOT NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_projects_code (code)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS releases (
  id INT NOT NULL AUTO_INCREMENT,
  project_id INT NOT NULL,
  version VARCHAR(50) NOT NULL,
  target_env VARCHAR(30) NOT NULL,
  status VARCHAR(30) NOT NULL,
  release_date DATE NULL,
  PRIMARY KEY (id),
  UNIQUE KEY uq_releases_project_version (project_id, version),
  CONSTRAINT fk_releases_project
    FOREIGN KEY (project_id) REFERENCES projects (id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS test_runs (
  id INT NOT NULL AUTO_INCREMENT,
  release_id INT NOT NULL,
  suite_name VARCHAR(150) NOT NULL,
  total_tests INT NOT NULL,
  passed INT NOT NULL,
  failed INT NOT NULL,
  skipped INT NOT NULL,
  duration_ms INT NOT NULL,
  executed_at DATETIME(6) NOT NULL,
  PRIMARY KEY (id),
  KEY ix_test_runs_release (release_id),
  CONSTRAINT fk_test_runs_release
    FOREIGN KEY (release_id) REFERENCES releases (id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS defects (
  id INT NOT NULL AUTO_INCREMENT,
  release_id INT NOT NULL,
  title VARCHAR(250) NOT NULL,
  description TEXT NULL,
  steps_to_reproduce TEXT NULL,
  expected_result TEXT NULL,
  actual_result TEXT NULL,
  severity VARCHAR(30) NOT NULL,
  status VARCHAR(30) NOT NULL,
  is_blocker TINYINT(1) NOT NULL DEFAULT 0,
  external_key VARCHAR(80) NULL,
  PRIMARY KEY (id),
  KEY ix_defects_release (release_id),
  CONSTRAINT fk_defects_release
    FOREIGN KEY (release_id) REFERENCES releases (id)
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS defect_attachments (
  id INT NOT NULL AUTO_INCREMENT,
  defect_id INT NOT NULL,
  file_name VARCHAR(255) NOT NULL,
  stored_name VARCHAR(80) NOT NULL,
  content_type VARCHAR(120) NOT NULL,
  kind VARCHAR(20) NOT NULL,
  size_bytes BIGINT NOT NULL,
  created_at DATETIME(6) NOT NULL,
  PRIMARY KEY (id),
  KEY ix_defect_attachments_defect (defect_id),
  CONSTRAINT fk_defect_attachments_defect
    FOREIGN KEY (defect_id) REFERENCES defects (id)
    ON DELETE CASCADE
) ENGINE=InnoDB;

CREATE TABLE IF NOT EXISTS release_gates (
  id INT NOT NULL AUTO_INCREMENT,
  release_id INT NOT NULL,
  rule_name VARCHAR(100) NOT NULL,
  passed TINYINT(1) NOT NULL,
  evaluated_at DATETIME(6) NOT NULL,
  PRIMARY KEY (id),
  KEY ix_release_gates_release (release_id),
  CONSTRAINT fk_release_gates_release
    FOREIGN KEY (release_id) REFERENCES releases (id)
) ENGINE=InnoDB;

-- Pass rate, flaky trend, and blocker counts by version.
CREATE OR REPLACE VIEW v_release_metrics AS
SELECT
  r.id AS release_id,
  p.id AS project_id,
  p.code AS project_code,
  p.name AS project_name,
  r.version,
  r.target_env,
  r.status,
  COALESCE(latest.total_tests, 0) AS total_tests,
  COALESCE(latest.passed, 0) AS passed,
  COALESCE(latest.failed, 0) AS failed,
  COALESCE(latest.skipped, 0) AS skipped,
  CASE
    WHEN COALESCE(latest.total_tests, 0) = 0 THEN 0
    ELSE ROUND(latest.passed * 100.0 / latest.total_tests, 2)
  END AS pass_rate,
  COALESCE(d.open_blockers, 0) AS open_blockers,
  COALESCE(d.open_defects, 0) AS open_defects,
  COALESCE(f.flaky_suites, 0) AS flaky_suites,
  COALESCE(runs.run_count, 0) AS test_run_count
FROM releases r
INNER JOIN projects p ON p.id = r.project_id
LEFT JOIN (
  SELECT
    t.release_id,
    SUM(t.total_tests) AS total_tests,
    SUM(t.passed) AS passed,
    SUM(t.failed) AS failed,
    SUM(t.skipped) AS skipped
  FROM test_runs t
  INNER JOIN (
    SELECT id
    FROM (
      SELECT
        id,
        ROW_NUMBER() OVER (
          PARTITION BY release_id, suite_name
          ORDER BY executed_at DESC, id DESC
        ) AS rn
      FROM test_runs
    ) ranked
    WHERE rn = 1
  ) latest_ids ON latest_ids.id = t.id
  GROUP BY t.release_id
) latest ON latest.release_id = r.id
LEFT JOIN (
  SELECT
    release_id,
    SUM(CASE WHEN is_blocker = 1 AND status IN ('Open', 'InProgress') THEN 1 ELSE 0 END) AS open_blockers,
    SUM(CASE WHEN status IN ('Open', 'InProgress') THEN 1 ELSE 0 END) AS open_defects
  FROM defects
  GROUP BY release_id
) d ON d.release_id = r.id
LEFT JOIN (
  SELECT release_id, COUNT(*) AS run_count
  FROM test_runs
  GROUP BY release_id
) runs ON runs.release_id = r.id
LEFT JOIN (
  SELECT release_id, COUNT(*) AS flaky_suites
  FROM (
    SELECT release_id, suite_name
    FROM test_runs
    GROUP BY release_id, suite_name
    HAVING COUNT(*) > 1
       AND MIN(failed) = 0
       AND MAX(failed) > 0
  ) flaky
  GROUP BY release_id
) f ON f.release_id = r.id;
