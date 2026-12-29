"""オートマトンを調べ、テストするべき文章だけを選ぶ。

    uvx --with aalpy==2.1.0 python select_cases.py          選び直して、tsv に書く
    uvx --with aalpy==2.1.0 python select_cases.py --check  tsv が今のオートマトンと合うかを確かめる

選び方は W 法。次の 2 つをつなげた文章を、全部作る。

    1. 全部の状態に行き、全部の矢印を 1 回は通る文章
    2. 着いた先がどの状態かを、見分けるための続き

本体の状態の数が図より多くなければ、図と違う動きを必ず見つけられる。
"""

import sys
from pathlib import Path

from aalpy.automata import Dfa, MealyMachine

WRONG = "誤り"
NAMES = {"\n": "改行"}


def enclosed():
    """囲み。run,[走る,経営する]

    正しい文章かどうかを答える。a は、ただの文字の代表。
    書いていない矢印は、すべて「誤り」に行く。
    """
    moves = {
        "行頭": {"a": "文字", ",": "区切りの後", "[": "囲みの中", "\n": "行頭"},
        "区切りの後": {"a": "文字", ",": "区切りの後", "[": "囲みの中", "\n": "行頭"},
        "文字": {"a": "文字", ",": "区切りの後", "\n": "行頭"},
        "囲みの中": {"a": "囲みの中", ",": "囲みの中", "]": "閉じた"},
        "閉じた": {",": "区切りの後", "\n": "行頭"},
        WRONG: {},
    }
    may_end = {"行頭", "区切りの後", "文字", "閉じた"}
    letters = "a,[]\n"

    machine = Dfa.from_state_setup(
        {state: (state in may_end, {letter: to.get(letter, WRONG) for letter in letters})
         for state, to in moves.items()})

    def row(text):
        state, path = "行頭", ["行頭"]
        for letter in text:
            state = moves[state].get(letter, WRONG)
            path.append(state)
        return ["正しい" if state in may_end else WRONG, " → ".join(path)]

    return machine, letters, ["文章", "答え", "通った状態"], row


def outline():
    """字下げ。何段でも深くなるので、4 種類の深さまでに区切って調べる。

    状態は、開いている深さの積み重ね。答えは、その行が何行の中に入るか。
    """
    letters = "0123"

    def move(stack, depth):
        return (*[outer for outer in stack if outer < depth], depth)

    name = lambda stack: " ".join(stack) or "なし"
    machine = MealyMachine.from_state_setup(
        {name(stack): {depth: (len(move(stack, depth)) - 1, name(move(stack, depth))) for depth in letters}
         for stack in states_from(move, letters)})

    def row(depths):
        stack, inside, path = (), [], ["なし"]
        for depth in depths:
            stack = move(stack, depth)
            inside.append(str(len(stack) - 1))
            path.append(name(stack))
        return ["".join(inside), " → ".join(path)]

    return machine, letters, ["各行の深さ", "何行の中に入るか", "積み重ね"], row


def states_from(move, letters):
    """始めの状態から行ける状態を、全部たどる。始めの状態を先頭に置く。"""
    found, waiting = {(): None}, [()]
    while waiting:
        stack = waiting.pop()
        for letter in letters:
            after = move(stack, letter)
            if after not in found:
                found[after] = None
                waiting.append(after)
    return found


def select(machine, letters):
    # 動きの同じ状態は、1 つにまとめてから調べる
    machine.minimize()
    machine.compute_prefixes()
    telling_apart = machine.compute_characterization_set() or [()]
    reached = [tuple(state.prefix) for state in machine.states]
    covering = {(), *reached, *(prefix + (letter,) for prefix in reached for letter in letters)}

    texts = {"".join(way + tuple(mark)) for way in covering for mark in telling_apart}

    # 1 行ずつ答えが出るなら、別の文章の書き出しと同じものは要らない
    if isinstance(machine, MealyMachine):
        texts = {text for text in texts if not any(other != text and other.startswith(text) for other in texts)}

    return sorted(texts, key=lambda text: (len(text), [letters.index(letter) for letter in text]))


def main():
    here, stale = Path(__file__).parent, []
    for automaton in (enclosed, outline):
        machine, letters, header, row = automaton()
        texts = select(machine, letters)
        lines = ["\t".join(header)]
        for text in texts:
            shown = "".join(NAMES.get(letter, letter) for letter in text) or "（空）"
            lines.append("\t".join([shown, *row(text)]))
        content, file = "\n".join(lines) + "\n", here / f"{automaton.__name__}.tsv"
        if "--check" not in sys.argv:
            file.write_text(content, encoding="utf-8")
        elif not file.exists() or file.read_text(encoding="utf-8") != content:
            stale.append(file.name)
        print(f"{file.name}: {len(texts)} 件", file=sys.stderr)

    if stale:
        sys.exit(f"オートマトンと合わないので、選び直してください: {', '.join(stale)}")


if __name__ == "__main__":
    main()
