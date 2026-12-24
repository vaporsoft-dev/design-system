// The buttons of WinUI 3, from the same CSS values as those of WPF and Avalonia. A style of WinUI has no triggers:
// what a button looks like while it is hovered, pressed, down or off stands in the visual states of its template.
import { FAMILIES } from './controls.mjs';
import { VARIANTS } from './plain.mjs';

const pascal = (name) => name.replace(/(^|-)(.)/g, (m, dash, c) => c.toUpperCase());
const product = (axes) => axes.reduce((acc, axis) => acc.flatMap((c) => [c, ...axis.map((v) => [...c, v])]), [[]]);
const value = (v) => (typeof v === 'object' ? `{ThemeResource ${v.res}}` : v);
const same = (a, b) => JSON.stringify(a) === JSON.stringify(b);
const SETTERS = ['Background', 'BorderBrush', 'BorderThickness', 'Foreground', 'Padding', 'Height', 'Width', 'FontFamily', 'FontSize', 'FontWeight'];

// Which look each state of WinUI has. The names are those of Button and ToggleButton.
const STATES = { Normal: 'base', PointerOver: 'hover', Pressed: 'pressed', Disabled: 'disabled', Checked: 'checked', CheckedPointerOver: 'checked', CheckedPressed: 'checked', Indeterminate: 'checked', IndeterminatePointerOver: 'checked', IndeterminatePressed: 'checked' };
const TARGETS = { Background: ['Box.Background'], BorderBrush: ['Box.BorderBrush'], Foreground: ['Label.Foreground', 'Lead.Foreground', 'Chevron.Foreground'], Opacity: ['Box.Opacity'] };

function state(name, looks) {
  const look = looks[STATES[name]];
  const setters = Object.entries(TARGETS).flatMap(([p, targets]) => (same(look[p], looks.base[p]) || look[p] === undefined ? [] : targets.map((t) => `<Setter Target="${t}" Value="${value(look[p])}"/>`)));
  if (look.RenderTransform?.translateY) setters.push(`<Setter Target="Shift.Y" Value="${look.RenderTransform.translateY}"/>`);
  if (name === 'CheckedDisabled') throw new Error(name);
  return setters.length ? `                <VisualState x:Name="${name}"><VisualState.Setters>${setters.join('')}</VisualState.Setters></VisualState>` : `                <VisualState x:Name="${name}"/>`;
}

function template(looks, chevron) {
  return `    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="ButtonBase">
          <Border x:Name="Box" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="{TemplateBinding CornerRadius}" Padding="{TemplateBinding Padding}">
            <VisualStateManager.VisualStateGroups>
              <VisualStateGroup x:Name="CommonStates">
${Object.keys(STATES).map((s) => state(s, looks)).join('\n')}
                <VisualState x:Name="CheckedDisabled"><VisualState.Setters><Setter Target="Box.Opacity" Value="${looks.disabled.Opacity}"/></VisualState.Setters></VisualState>
              </VisualStateGroup>
            </VisualStateManager.VisualStateGroups>
            <Border.RenderTransform><TranslateTransform x:Name="Shift"/></Border.RenderTransform>
            <vs:Beside Spacing="8" HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="{TemplateBinding VerticalContentAlignment}">
              <vs:Icon x:Name="Lead" Kind="{Binding (vs:Icon.Lead), RelativeSource={RelativeSource TemplatedParent}}" Foreground="{TemplateBinding Foreground}" Visibility="{Binding (vs:Icon.Lead), RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource Vs.Shown}}"/>
              <ContentPresenter x:Name="Label" Content="{Binding Content, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource Vs.Capitals}}" ContentTemplate="{TemplateBinding ContentTemplate}" ContentTransitions="{TemplateBinding ContentTransitions}" Foreground="{TemplateBinding Foreground}" Visibility="{Binding Content, RelativeSource={RelativeSource TemplatedParent}, Converter={StaticResource Vs.Shown}}"/>
              <vs:Icon x:Name="Chevron" Kind="chevron-down" Foreground="{TemplateBinding Foreground}"${chevron ? '' : ' Visibility="Collapsed"'}/>
            </vs:Beside>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>`;
}

export function winuiControls() {
  const [button] = FAMILIES;
  const out = [];
  for (const variants of product(button.axes)) {
    const combo = [button.name, ...variants];
    const looks = Object.fromEntries(['base', ...button.states].map((s) => [s, button.props(combo, s)]));
    const key = ['Vs.Button', ...variants.map((v) => pascal(VARIANTS[v] || v))].join('.');
    const setters = SETTERS.filter((p) => looks.base[p] !== undefined).map((p) => `    <Setter Property="${p}" Value="${value(looks.base[p])}"/>`);
    if (looks.base.LetterSpacing) setters.push(`    <Setter Property="CharacterSpacing" Value="${Math.round((parseFloat(looks.base.LetterSpacing.av) / parseFloat(looks.base.FontSize)) * 1000)}"/>`);
    out.push(`  <Style x:Key="${key}" TargetType="ButtonBase"${variants.length ? ' BasedOn="{StaticResource Vs.Button}"' : ''}>\n${[
      ...(variants.length ? [] : [
        '    <Setter Property="HorizontalContentAlignment" Value="Center"/>', '    <Setter Property="VerticalContentAlignment" Value="Center"/>', '    <Setter Property="CornerRadius" Value="2"/>', '    <Setter Property="MinWidth" Value="0"/>',
        '    <Setter Property="UseSystemFocusVisuals" Value="True"/>', '    <Setter Property="FocusVisualPrimaryBrush" Value="{ThemeResource Vs.Brush.Focus}"/>', '    <Setter Property="FocusVisualPrimaryThickness" Value="2"/>', '    <Setter Property="FocusVisualSecondaryThickness" Value="0"/>', '    <Setter Property="FocusVisualMargin" Value="-4"/>',
      ]), ...setters, template(looks)].join('\n')}\n  </Style>`);
    if (!variants.length) {
      for (const t of ['Button', 'ToggleButton', 'RepeatButton']) out.push(`  <Style TargetType="${t}" BasedOn="{StaticResource Vs.Button}"/>`);
      out.push(`  <!-- It opens something, so it has an arrow. -->\n  <Style TargetType="DropDownButton" BasedOn="{StaticResource Vs.Button}">\n${template(looks, true)}\n  </Style>`);
    }
  }
  return `  <vs:KitConverter x:Key="Vs.Shown" To="Shown"/>\n  <vs:KitConverter x:Key="Vs.Capitals" To="Capitals"/>\n${out.join('\n')}\n`;
}
