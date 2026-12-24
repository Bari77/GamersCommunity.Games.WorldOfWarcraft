import { ConductLabels } from "@gamerscommunity-dev/gc-ui";

/** Translations of the dialog that asks which rule a content breaks. */
export function conductLabels(): ConductLabels {
    return {
        rules: {
            harassment: $localize`:@@wow.conduct.rules.harassment:Insults, threats or harassment`,
            hate: $localize`:@@wow.conduct.rules.hate:Hateful or discriminatory content`,
            sexual: $localize`:@@wow.conduct.rules.sexual:Sexual content or danger for a minor`,
            privacy: $localize`:@@wow.conduct.rules.privacy:Private information`,
            spam: $localize`:@@wow.conduct.rules.spam:Spam, scam or advertising`,
            cheating: $localize`:@@wow.conduct.rules.cheating:Cheating or account selling`,
            rights: $localize`:@@wow.conduct.rules.rights:Stolen content or identity`,
            illegal: $localize`:@@wow.conduct.rules.illegal:Other illegal content`,
        },
        report: {
            heading: $localize`:@@wow.conduct.report.heading:Report this content`,
            ruleLegend: $localize`:@@wow.conduct.report.ruleLegend:What is the problem?`,
            textLabel: $localize`:@@wow.conduct.report.textLabel:Details (optional)`,
            textHint: $localize`:@@wow.conduct.report.textHint:By sending this, you confirm in good faith that it is accurate. The reported person is not told who you are.`,
            submit: $localize`:@@wow.conduct.report.submit:Send the report`,
        },
        removal: {
            heading: $localize`:@@wow.conduct.removal.heading:Delete this content`,
            ruleLegend: $localize`:@@wow.conduct.removal.ruleLegend:Broken rule`,
            textLabel: $localize`:@@wow.conduct.removal.textLabel:Explanation for the author`,
            textHint: $localize`:@@wow.conduct.removal.textHint:The author will read this text. Do not name the person who reported the content.`,
            submit: $localize`:@@wow.conduct.removal.submit:Delete and tell the author`,
        },
        cancel: $localize`:@@wow.conduct.cancel:Cancel`,
    };
}
