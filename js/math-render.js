// Конвертер LaTeX в читаемый Unicode текст для мессенджеров
const GREEK_MAP = {
    'alpha': 'α', 'beta': 'β', 'gamma': 'γ', 'delta': 'δ',
    'epsilon': 'ε', 'varepsilon': 'ε', 'zeta': 'ζ', 'eta': 'η',
    'theta': 'θ', 'vartheta': 'θ', 'iota': 'ι', 'kappa': 'κ',
    'lambda': 'λ', 'mu': 'μ', 'nu': 'ν', 'xi': 'ξ',
    'pi': 'π', 'rho': 'ρ', 'sigma': 'σ', 'tau': 'τ',
    'upsilon': 'υ', 'phi': 'φ', 'varphi': 'φ', 'chi': 'χ',
    'psi': 'ψ', 'omega': 'ω',
    'Gamma': 'Γ', 'Delta': 'Δ', 'Theta': 'Θ', 'Lambda': 'Λ',
    'Xi': 'Ξ', 'Pi': 'Π', 'Sigma': 'Σ', 'Upsilon': 'Υ',
    'Phi': 'Φ', 'Psi': 'Ψ', 'Omega': 'Ω'
};

const SUB_MAP = {
    '0': '₀', '1': '₁', '2': '₂', '3': '₃', '4': '₄',
    '5': '₅', '6': '₆', '7': '₇', '8': '₈', '9': '₉',
    '+': '₊', '-': '₋', '=': '₌', '(': '₍', ')': '₎',
    'a': 'ₐ', 'e': 'ₑ', 'h': 'ₕ', 'i': 'ᵢ', 'j': 'ⱼ',
    'k': 'ₖ', 'l': 'ₗ', 'm': 'ₘ', 'n': 'ₙ', 'o': 'ₒ',
    'p': 'ₚ', 'r': 'ᵣ', 's': 'ₛ', 't': 'ₜ', 'u': 'ᵤ',
    'v': 'ᵥ', 'x': 'ₓ', '.': '.'
};

const SUP_MAP = {
    '0': '⁰', '1': '¹', '2': '²', '3': '³', '4': '⁴',
    '5': '⁵', '6': '⁶', '7': '⁷', '8': '⁸', '9': '⁹',
    '+': '⁺', '-': '⁻', '=': '⁼', '(': '⁽', ')': '⁾',
    'a': 'ᵃ', 'b': 'ᵇ', 'c': 'ᶜ', 'd': 'ᵈ', 'e': 'ᵉ',
    'f': 'ᶠ', 'g': 'ᵍ', 'h': 'ʰ', 'i': 'ⁱ', 'j': 'ʲ',
    'k': 'ᵏ', 'l': 'ˡ', 'm': 'ᵐ', 'n': 'ⁿ', 'o': 'ᵒ',
    'p': 'ᵖ', 'r': 'ʳ', 's': 'ˢ', 't': 'ᵗ', 'u': 'ᵘ',
    'v': 'ᵛ', 'w': 'ʷ', 'x': 'ˣ', 'y': 'ʸ', 'z': 'ᶻ',
    '°': '°'
};

function toSubscript(str) {
    let res = '';
    for (let ch of str) res += SUB_MAP[ch] !== undefined ? SUB_MAP[ch] : ch;
    return res;
}

function toSuperscript(str) {
    let res = '';
    let canConvert = true;
    for (let ch of str) {
        if (SUP_MAP[ch] === undefined) { canConvert = false; break; }
    }
    if (!canConvert) return `^(${str})`;
    for (let ch of str) res += SUP_MAP[ch];
    return res;
}

function findMatchingBrace(str, startIdx) {
    let depth = 0;
    for (let i = startIdx; i < str.length; i++) {
        if (str[i] === '{') depth++;
        else if (str[i] === '}') {
            depth--;
            if (depth === 0) return i;
        }
    }
    return -1;
}

function formatFraction(num, den) {
    num = num.trim();
    den = den.trim();
    if (/^[0-9a-zA-Zα-ωΑ-Ω°]+$/.test(num) && /^[0-9a-zA-Zα-ωΑ-Ω°]+$/.test(den)) {
        return `${num}/${den}`;
    }
    let numStr = ((num.startsWith('(') && num.endsWith(')')) || /^√\([^()]+\)$/.test(num)) ? num : `(${num})`;
    let denStr = (/^[0-9a-zA-Zα-ωΑ-Ω°]+$/.test(den)) ? den : ((den.startsWith('(') && den.endsWith(')')) ? den : `(${den})`);
    return `${numStr} / ${denStr}`;
}

function replaceFractions(str) {
    let result = "";
    let i = 0;
    while (i < str.length) {
        if (str.startsWith("\\frac{", i)) {
            let start = str.indexOf('{', i);
            let numEnd = findMatchingBrace(str, start);
            if (numEnd !== -1) {
                let nextOpen = str.indexOf('{', numEnd);
                if (nextOpen !== -1 && str.substring(numEnd + 1, nextOpen).trim() === "") {
                    let denEnd = findMatchingBrace(str, nextOpen);
                    if (denEnd !== -1) {
                        let num = replaceFractions(str.substring(start + 1, numEnd)).trim();
                        let den = replaceFractions(str.substring(nextOpen + 1, denEnd)).trim();
                        result += formatFraction(num, den);
                        i = denEnd + 1;
                        continue;
                    }
                }
            }
        }
        result += str[i];
        i++;
    }
    return result;
}

function formatMathForMessenger(rawText) {
    if (!rawText) return "";
    let text = rawText;

    text = text.replace(/<br\s*\/?>/gi, '\n');
    text = text.replace(/<[^>]+>/g, '');
    text = text.replace(/&nbsp;/g, ' ').replace(/&lt;/g, '<').replace(/&gt;/g, '>').replace(/&amp;/g, '&');

    text = text.replace(/\\?begin\{cases\}([\s\S]*?)\\?end\{cases\}\.?/gi, (match, inner) => {
        let eqLines = inner.split(/\\\\|\\cr|\r?\n/).map(l => l.trim()).filter(Boolean);
        return eqLines.length > 1 ? "\n{ " + eqLines.join("\n{ ") : "{ " + inner.trim() + " }";
    });

    text = text.replace(/\^\{\\circ\}\s*C\b|\^\\circ\s*C\b/g, '°C');
    text = text.replace(/\^\{\\circ\}|\^\\circ|\^\{°\}|\^°|\^\(°\)|\^o\b/g, '°');
    text = text.replace(/\\degree/g, '°');
    text = text.replace(/\\circ\b/g, '°');

    for (const [name, sym] of Object.entries(GREEK_MAP)) {
        text = text.replace(new RegExp('\\\\' + name + '\\b', 'g'), sym);
        text = text.replace(new RegExp('\\b' + name + '\\b', 'g'), sym);
    }

    text = text.replace(/\\(d|t|c)?frac/g, '\\frac');
    text = text.replace(/\\sqrt\[([^{}]+)\]\{([^{}]+)\}/g, (m, deg, val) => `${toSuperscript(deg)}√(${val})`);
    text = text.replace(/\\sqrt\{([^{}]+)\}/g, '√($1)');
    text = text.replace(/\\sqrt/g, '√');

    text = replaceFractions(text);
    text = text.replace(/\\frac\s*(\w)\s*(\w)/g, '$1/$2');

    text = text.replace(/\\sin/g, 'sin');
    text = text.replace(/\\cos/g, 'cos');
    text = text.replace(/\\tan|\\tg/g, 'tg');
    text = text.replace(/\\cot|\\ctg/g, 'ctg');
    text = text.replace(/\\arcsin/g, 'arcsin');
    text = text.replace(/\\arccos/g, 'arccos');
    text = text.replace(/\\arctg|\\arctan/g, 'arctg');
    text = text.replace(/\\arcctg|\\arccot/g, 'arcctg');
    text = text.replace(/\\log/g, 'log').replace(/\\ln/g, 'ln').replace(/\\lg/g, 'lg');

    text = text.replace(/_\{([^{}]+)\}/g, (m, val) => toSubscript(val));
    text = text.replace(/_([0-9a-zA-Zα-ωΑ-Ω])/g, (m, val) => toSubscript(val));
    text = text.replace(/\^\{([^{}]+)\}/g, (m, val) => toSuperscript(val));
    text = text.replace(/\^([0-9a-zA-Zα-ωΑ-Ω])/g, (m, val) => toSuperscript(val));

    text = text.replace(/\^\(°\)/g, '°');
    text = text.replace(/\^°/g, '°');

    text = text.replace(/\\cdot/g, ' · ');
    text = text.replace(/\\times/g, ' · ');
    text = text.replace(/(?<=\d|\))\s*imes\b/g, ' · ');
    text = text.replace(/\\div/g, ' : ');
    text = text.replace(/\\pm/g, ' ± ');
    text = text.replace(/\\le|\\leq/g, ' ≤ ');
    text = text.replace(/\\ge|\\geq/g, ' ≥ ');
    text = text.replace(/\\neq/g, ' ≠ ');
    text = text.replace(/\\approx/g, ' ≈ ');
    text = text.replace(/\\pi/g, 'π');
    text = text.replace(/\\infty/g, '∞');

    text = text.replace(/\$+/g, '');
    text = text.replace(/\\\(\vert{}\\\)/g, '');
    text = text.replace(/\\\[\vert{}\\\]/g, '');
    text = text.replace(/\\left\(/g, '(').replace(/\\right\)/g, ')');
    text = text.replace(/\\left\[/g, '[').replace(/\\right\]/g, ']');
    text = text.replace(/\\left\\\{/g, '{').replace(/\\right\\\}/g, '}');
    text = text.replace(/\\left\.|\\right\./g, '');

    text = text.replace(/\\(?:text|mathrm|mathbf)\{([^{}]+)\}/g, '$1');
    text = text.replace(/\\[a-zA-Z]+/g, m => m.replace('\\', ''));
    text = text.replace(/\\/g, '');
    text = text.replace(/\(\(([^\(\)]+)\)\)/g, '($1)');
    text = text.replace(/[ \t]+/g, ' ').trim();

    return text;
}

function triggerMathJax(containers) {
    if (window.MathJax && typeof window.MathJax.typesetPromise === 'function') {
        window.MathJax.typesetPromise(containers).catch(err => console.error("MathJax error:", err));
    }
}

function renderStructuredSolutionHtml(task) {
    if (!task) return "";

    let structured = task.StructuredSolution || task.structuredSolution || null;

    const solText = task.Solution || task.solution || "";
    const ansText = task.Answer || task.answer || "";

    if (!structured && typeof solText === 'string' && solText.trim().startsWith('{') && solText.includes('"steps"')) {
        try {
            structured = JSON.parse(solText);
        } catch (e) {
            structured = null;
        }
    }

    if (!structured || !structured.steps || structured.steps.length === 0) {
        return `
            <div class="task-solution-body" style="white-space: pre-line;">
                ${escapeHtmlWithLineBreaks(solText)}
                ${ansText ? `<div style="margin-top: 6px;"><b>Ответ:</b> <code>${escapeHtml(ansText)}</code></div>` : ''}
            </div>
        `;
    }

    let html = `<div class="solution-container">`;

    if (structured.methodName) {
        html += `<div class="solution-method-header">${escapeHtml(structured.methodName)}</div>`;
    }

    structured.steps.forEach(step => {
        html += `
            <div class="solution-step-card">
                <div class="step-card-header">
                    <span class="step-badge-num">${step.stepNumber}</span>
                    <span class="step-card-title">${escapeHtml(step.title || `Шаг ${step.stepNumber}`)}</span>
                </div>
        `;

        if (step.formulaLatex) {
            html += `<div class="step-formula-block">$${step.formulaLatex}$</div>`;
        }

        if (step.computationLatex) {
            html += `<div class="step-computation-block">$${step.computationLatex}$</div>`;
        }

        if (step.explanation) {
            html += `<div class="step-explanation-text">${escapeHtml(step.explanation)}</div>`;
        }

        html += `</div>`;
    });

    const finalAns = structured.finalAnswerLatex || structured.finalAnswerPlain || ansText || "—";
    html += `
        <div class="solution-final-answer">
            <b>Ответ:</b> $${escapeHtml(finalAns)}$
        </div>
    </div>`;

    return html;
}