Resolve paths that a user wrote against a base folder, exactly as table jobs do, with `${NAME}` environment-variable
expansion. `PathResolver` also detects `${NAME}` references without reading the environment, so untrusted text can be
refused.
