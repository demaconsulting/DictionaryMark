Resolve paths that a user wrote against a base folder, exactly as table jobs do, with `${NAME}` environment-variable
expansion, which DemaConsulting.FileScope does not provide. `PathResolver` also detects `${NAME}` references without
reading the environment, so untrusted text can be refused. Confining what a path may reach is FileScope's job.
