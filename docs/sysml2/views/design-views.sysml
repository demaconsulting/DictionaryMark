// Views rendered into docs/design/generated/ for the Design document.
// Per SysML2Tools syntax, 'expose' is only valid inside a named 'view' usage
// (not a 'view def' definition), and it - not 'render' - is what scopes the
// rendered diagram content.
//
// The repository holds two systems: the DictionaryMarkCore library (subsystems Dictionary,
// Configuration, Files and Paths) and the DictionaryMark command-line tool (Program and the
// subsystems Cli, SelfTest and Utilities). Each system and subsystem has its own view.
package DictionaryMarkDesignViews {
    private import StandardViewDefinitions::*;
    private import DictionaryMarkCore::*;
    private import DictionaryMark::*;

    view SoftwareStructureView : InterconnectionView {
        expose DictionaryMarkCore::DictionaryMarkCoreSystem;
        expose DictionaryMark::DictionaryMarkSystem;
        filter not (@SysML::Documentation);
    }

    view DictionaryMarkCoreView {
        expose DictionaryMarkCoreSystem;
    }

    view DictionaryView {
        expose DictionarySubsystem;
    }

    view ConfigurationView {
        expose ConfigurationSubsystem;
    }

    view FilesView {
        expose FilesSubsystem;
    }

    view PathsView {
        expose PathsSubsystem;
    }

    view DictionaryMarkView {
        expose DictionaryMarkSystem;
    }

    view CliView {
        expose CliSubsystem;
    }

    view SelfTestView {
        expose SelfTestSubsystem;
    }

    view UtilitiesView {
        expose UtilitiesSubsystem;
    }

    view ToolchainView : InterconnectionView {
        expose OtsTools::Toolchain;
        filter not (@SysML::Documentation);
    }
}